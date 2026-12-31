using System.Net;
using System.Text;
using System.Text.Json;
using AlertaRio.Api;
using AlertaRio.Infrastructure.Live;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Xunit;

namespace AlertaRio.ContractTests;

public sealed class RiseRankingTests
{
    private sealed class FixedClock(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }

    // Station 80 rises 2 m, station 81 rises 0.5 m, station 82 only has a one-reading spike.
    private sealed class FakeIna : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var path = request.RequestUri!.AbsolutePath;
            var ids = new[] { 80, 81, 82 };
            string json;
            if (path.EndsWith("/estaciones"))
                json = "[" + string.Join(',', ids.Select(id =>
                    $$$"""{"id":{{{id}}},"nombre":"E{{{id}}}","rio":"URUGUAY","public":true,"geom":{"coordinates":[-58,-31]}}""")) + "]";
            else if (path.EndsWith("/series"))
                json = "[" + string.Join(',', ids.Select(id =>
                    $$$"""{"id":{{{id}}},"estacion":{"id":{{{id}}}}}""")) + "]";
            else
                json = "[" + string.Join(',', Enumerable.Range(23, 8).SelectMany(day => new[]
                {
                    Reading(80, day, "03", 3m + (day - 23) * 2m / 7),
                    Reading(81, day, "03", day < 27 ? 4m : 4.5m),
                    Reading(82, day, "03", 2m), Reading(82, day, "09", 2m),
                    Reading(82, day, "15", day == 26 ? 9m : 2m),
                })) + "]";
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(json, Encoding.UTF8, "application/json")
            });
        }

        private static string Reading(int series, int day, string hour, decimal value) =>
            FormattableString.Invariant(
                $$"""{"series_id":{{series}},"timestart":"2026-12-{{day}}T{{hour}}:00:00Z","valor":{{value:0.00}}}""");
    }

    [Fact]
    public async Task Ranking_orders_sustained_rises_and_ignores_spikes()
    {
        var clock = new FixedClock(DateTimeOffset.Parse("2026-12-30T20:00:00Z"));
        await using var app = ApiHost.Build(new WebApplicationOptions
        {
            EnvironmentName = "Production",
            ApplicationName = typeof(ApiHost).Assembly.GetName().Name
        }, builder => builder.Configuration["LiveData:Enabled"] = "true",
            services =>
            {
                services.RemoveAll<TimeProvider>();
                services.AddSingleton<TimeProvider>(clock);
                services.RemoveAll<InaLiveSource>();
                services.AddSingleton(new InaLiveSource(new HttpClient(new FakeIna()), clock));
            });
        app.Urls.Add("http://127.0.0.1:0");
        await app.StartAsync();
        var address = app.Services.GetRequiredService<IServer>().Features
            .Get<IServerAddressesFeature>()!.Addresses.Single();
        using var client = new HttpClient { BaseAddress = new Uri(address) };

        using var ranking = JsonDocument.Parse(await client.GetStringAsync("/v1/rankings/rises"));
        using var overview = JsonDocument.Parse(await client.GetStringAsync("/v1/overview"));
        await app.StopAsync();

        Assert.Equal(new[] { "ina-80 2.00", "ina-81 0.50" },
            ranking.RootElement.GetProperty("items").EnumerateArray().Select(item =>
                FormattableString.Invariant(
                    $"{item.GetProperty("stationId").GetString()} {item.GetProperty("rise").GetDecimal():0.00}")));
        Assert.Equal(3, overview.RootElement.GetProperty("stations").GetArrayLength());
    }
}
