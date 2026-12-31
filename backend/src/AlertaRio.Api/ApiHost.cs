using System.Diagnostics;
using AlertaRio.Api.Features;
using AlertaRio.Application.Ports;
using AlertaRio.Infrastructure.Ingestion;
using AlertaRio.Infrastructure.Live;
using AlertaRio.Infrastructure.Providers;
using AlertaRio.Infrastructure.Synthetic;
using Microsoft.Extensions.FileProviders;
using Npgsql;

namespace AlertaRio.Api;

public static class ApiHost
{
    public static WebApplication Build(string[] args) => Build(new WebApplicationOptions { Args = args });

    public static WebApplication Build(
        WebApplicationOptions options,
        Action<WebApplicationBuilder>? configure = null,
        Action<IServiceCollection>? configureServices = null)
    {
        var builder = WebApplication.CreateBuilder(options);
        configure?.Invoke(builder);
        // Container hosts such as Vercel say where to listen with PORT.
        if (builder.Configuration["PORT"] is { Length: > 0 } port &&
            string.IsNullOrEmpty(builder.Configuration["urls"]))
            builder.WebHost.UseUrls($"http://0.0.0.0:{port}");
        builder.Services.AddProblemDetails();
        builder.Services.AddOpenApi(options => options.AddDocumentTransformer(
            (document, _, _) =>
            {
                document.Servers?.Clear();
                return Task.CompletedTask;
            }));
        builder.Services.AddSingleton(TimeProvider.System);

        var persistedSummaryEnabled = builder.Environment.IsDevelopment()
            && builder.Configuration.GetValue<bool>("PersistedSummary:Enabled");
        var publishedEnabled = builder.Configuration.GetValue<bool>("PublishedData:Enabled");
        var syntheticEnabled = builder.Environment.IsDevelopment()
            && builder.Configuration.GetValue<bool>("SyntheticData:Enabled");
        var collectingEnabled = builder.Configuration.GetValue<bool>("ColdStart:Enabled");
        if (publishedEnabled && (persistedSummaryEnabled || syntheticEnabled || collectingEnabled))
            throw new InvalidOperationException(
                "Published data cannot be combined with preview or cold-start modes.");
        var liveEnabled = builder.Configuration.GetValue<bool>("LiveData:Enabled");
        if (liveEnabled && (publishedEnabled || persistedSummaryEnabled ||
            syntheticEnabled || collectingEnabled))
            throw new InvalidOperationException("Live data cannot be combined with other modes.");
        if (liveEnabled)
        {
            builder.Services.AddSingleton(services => new InaLiveSource(
                ProviderHttpClientFactory.CreateIna(),
                services.GetRequiredService<TimeProvider>(),
                new ProvincialLevelsClient(new HttpClient
                {
                    Timeout = TimeSpan.FromSeconds(10),
                    MaxResponseContentBufferSize = 256 * 1024
                })));
            builder.Services.AddSingleton(services => new InaContextSource(
                ProviderHttpClientFactory.CreateIna(),
                services.GetRequiredService<TimeProvider>()));
            builder.Services.AddSingleton(services =>
            {
                var client = ProviderHttpClientFactory.CreateGeoRef();
                client.Timeout = TimeSpan.FromSeconds(5);
                return new GeoRefPlaceClient(client, services.GetRequiredService<TimeProvider>());
            });
            builder.Services.AddSingleton<InaLiveReader>();
            builder.Services.AddSingleton<IPublicDataReader>(s => s.GetRequiredService<InaLiveReader>());
            builder.Services.AddSingleton<IPersistedHistoryReader>(s => s.GetRequiredService<InaLiveReader>());
            builder.Services.AddSingleton<IPersistedStationMapReader>(s => s.GetRequiredService<InaLiveReader>());
        }
        else if (publishedEnabled || persistedSummaryEnabled)
        {
            var connectionString = builder.Configuration.GetConnectionString("Ingestion")
                ?? throw new InvalidOperationException("Ingestion connection string is required.");
            builder.Services.AddSingleton(NpgsqlDataSource.Create(connectionString));
            builder.Services.AddSingleton<IPersistedSummaryReader>(services =>
                new PostgresSummaryReader(
                    services.GetRequiredService<NpgsqlDataSource>(),
                    services.GetRequiredService<TimeProvider>(),
                    synthetic: !publishedEnabled));
            builder.Services.AddSingleton<IPersistedStationMapReader>(services =>
                new PostgresStationMapReader(
                    services.GetRequiredService<NpgsqlDataSource>(),
                    synthetic: !publishedEnabled));
            builder.Services.AddSingleton<IPersistedHistoryReader>(services =>
                new PostgresHistoryReader(
                    services.GetRequiredService<NpgsqlDataSource>(),
                    services.GetRequiredService<TimeProvider>(),
                    synthetic: !publishedEnabled));
            builder.Services.AddSingleton<IPublicDataReader>(services =>
                publishedEnabled
                    ? new PostgresPublicDataReader(
                        services.GetRequiredService<NpgsqlDataSource>(),
                        services.GetRequiredService<IPersistedSummaryReader>())
                    : new UnavailablePublicDataReader());
        }
        else if (syntheticEnabled)
        {
            builder.Services.AddSingleton<IPublicDataReader, SyntheticPublicDataReader>();
            builder.Services.AddSingleton<IPersistedHistoryReader, SyntheticHistoryReader>();
        }
        else if (collectingEnabled)
        {
            builder.Services.AddSingleton<IPublicDataReader, CollectingPublicDataReader>();
            builder.Services.AddSingleton<IPersistedHistoryReader, SyntheticHistoryReader>();
        }
        else
            builder.Services.AddSingleton<IPublicDataReader, UnavailablePublicDataReader>();
        configureServices?.Invoke(builder.Services);

        var app = builder.Build();
        app.UseExceptionHandler();
        app.Use(async (context, next) =>
        {
            try
            {
                await next(context);
            }
            catch (ProviderFetchException) when (!context.Response.HasStarted)
            {
                await ApiProblems.Create(context, StatusCodes.Status503ServiceUnavailable,
                    "sourceUnavailable", "The data source did not respond.")
                    .ExecuteAsync(context);
            }
        });

        if (app.Environment.IsDevelopment()) app.MapOpenApi();

        // Optional: serve the compiled web app from the same origin as the API.
        var webRoot = app.Configuration["Web:Root"];
        if (!string.IsNullOrWhiteSpace(webRoot))
        {
            var path = Path.GetFullPath(webRoot);
            if (!File.Exists(Path.Combine(path, "index.html")))
                throw new InvalidOperationException(
                    $"Web:Root has no index.html: {path}. Run 'npm run build' in apps/web first.");
            var files = new PhysicalFileProvider(path);
            app.MapWebPages(path);
            app.UseStaticFiles(new StaticFileOptions
            {
                FileProvider = files,
                ServeUnknownFileTypes = true,
                OnPrepareResponse = context =>
                    context.Context.Response.Headers.CacheControl = "no-cache"
            });
        }

        app.MapGet("/health/live", () => Results.Ok(new { status = "live" }))
            .ExcludeFromDescription();
        app.MapGet("/health/ready", (IPublicDataReader reader, HttpContext context) =>
                reader.IsConfigured
                    ? Results.Ok(new
                    {
                        status = "ready",
                        synthetic = reader.IsSynthetic,
                        collecting = reader.IsCollecting
                    })
                    : ApiProblems.Create(context, StatusCodes.Status503ServiceUnavailable,
                        "dataNotConfigured", "No public data source is configured."))
            .ExcludeFromDescription();
        app.MapGet("/health/storage", async (IServiceProvider services, HttpContext context) =>
            {
                var dataSource = services.GetService<NpgsqlDataSource>();
                if (dataSource is null)
                    return Results.Json(new { status = "notConfigured" }, statusCode: 503);

                var status = await StorageHealth.CheckAsync(dataSource, context.RequestAborted);
                return Results.Json(new { status }, statusCode: status == "ready" ? 200 : 503);
            })
            .ExcludeFromDescription();
        app.MapGet("/health/worker", async (IServiceProvider services,
            TimeProvider clock, HttpContext context) =>
            {
                var dataSource = services.GetService<NpgsqlDataSource>();
                if (dataSource is null)
                    return Results.Json(new { status = "notConfigured" }, statusCode: 503);
                var status = await WorkerHealth.CheckAsync(dataSource, clock,
                    context.RequestAborted);
                return Results.Json(new { status }, statusCode: status == "ready" ? 200 : 503);
            })
            .ExcludeFromDescription();

        app.MapPublicDataEndpoints();
        app.MapGet("/health/data", async (IServiceProvider services, HttpContext context) =>
            {
                var dataSource = services.GetService<NpgsqlDataSource>();
                if (dataSource is null)
                    return Results.Json(new { status = "notConfigured" }, statusCode: 503);
                try
                {
                    var healthy = await DataQualityHealth.CheckAsync(dataSource, context.RequestAborted);
                    return Results.Json(new { status = healthy ? "ready" : "dataNeedsReview" },
                        statusCode: healthy ? 200 : 503);
                }
                catch (NpgsqlException)
                {
                    return Results.Json(new { status = "storageUnavailable" }, statusCode: 503);
                }
            })
            .ExcludeFromDescription();
        if (app.Configuration.GetValue<bool>("Web:OpenBrowser"))
            app.Lifetime.ApplicationStarted.Register(() => Process.Start(
                new ProcessStartInfo(app.Urls.First()) { UseShellExecute = true }));
        return app;
    }
}
