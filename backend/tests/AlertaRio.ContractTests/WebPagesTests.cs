using System.Net;
using System.Text;
using System.Text.Json;
using AlertaRio.Api;
using AlertaRio.Infrastructure.Live;
using AlertaRio.Infrastructure.Providers;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Xunit;

namespace AlertaRio.ContractTests;

public sealed class WebPagesTests
{
    [Fact]
    public async Task Station_page_has_its_own_title_description_and_readable_content()
    {
        await using var site = await Site.Start();

        var (status, html) = await site.Get("/rio/uruguay/colon");

        Assert.Equal(HttpStatusCode.OK, status);
        Assert.Contains("<title>Altura del río Uruguay en Colón hoy | AlertaRío</title>", html);
        Assert.Contains("<link rel=\"canonical\" href=\"https://example.test/rio/uruguay/colon\">", html);
        Assert.Contains("og:image\" content=\"https://example.test/og.png\"", html);
        Assert.Contains("2,00 m", html);
        Assert.Contains("Sube 11 cm en 24 h", html);
        Assert.Contains("No es un aviso oficial", html);
        Assert.Contains("application/ld+json", html);
        Assert.DoesNotContain("<div id=\"app\"></div>", html);
    }

    [Fact]
    public async Task Text_from_the_provider_is_escaped()
    {
        await using var site = await Site.Start();

        var (_, html) = await site.Get("/rio/uruguay/x-script-alert-1-script-9999");

        Assert.DoesNotContain("<script>alert(1)", html);
        Assert.DoesNotContain("</script>\"", html);
        Assert.Contains("&lt;script&gt;", html);
    }

    [Theory]
    [InlineData("/rio/uruguay/no-existe")]
    [InlineData("/no-existe")]
    public async Task Unknown_addresses_are_not_found(string path)
    {
        await using var site = await Site.Start();
        Assert.Equal(HttpStatusCode.NotFound, (await site.Get(path)).Status);
    }

    [Theory]
    [InlineData("/", "Altura de los ríos hoy | AlertaRío")]
    [InlineData("/mapa", "Mapa de estaciones | AlertaRío")]
    [InlineData("/panorama", "Panorama de los ríos | AlertaRío")]
    [InlineData("/favoritos", "Favoritos | AlertaRío")]
    [InlineData("/fuentes", "Fuentes | AlertaRío")]
    public async Task Each_page_has_its_title(string path, string title)
    {
        await using var site = await Site.Start();
        var (status, html) = await site.Get(path);
        Assert.Equal(HttpStatusCode.OK, status);
        Assert.Contains($"<title>{title}</title>", html);
    }

    [Fact]
    public async Task Sitemap_and_robots_use_the_configured_domain()
    {
        await using var site = await Site.Start();

        Assert.Contains("<loc>https://example.test/rio/uruguay/colon</loc>", (await site.Get("/sitemap.xml")).Body);
        Assert.Contains("Sitemap: https://example.test/sitemap.xml", (await site.Get("/robots.txt")).Body);
    }

    [Fact]
    public async Task A_known_station_is_reported_unavailable_when_the_source_is_down()
    {
        await using var site = await Site.Start(inaDown: true);
        Assert.Equal(HttpStatusCode.ServiceUnavailable, (await site.Get("/rio/uruguay/colon")).Status);
    }

    [Fact]
    public async Task Parana_stretches_are_one_river_with_their_own_name_kept()
    {
        await using var site = await Site.Start();

        using var overview = JsonDocument.Parse((await site.Get("/v1/overview")).Body);
        var station = overview.RootElement.GetProperty("stations").EnumerateArray()
            .Single(item => item.GetProperty("stationId").GetString() == "ina-29");

        Assert.Equal("Paraná", station.GetProperty("river").GetString());
        Assert.Equal("Inferior", station.GetProperty("reach").GetString());
        Assert.Equal("/rio/parana/parana", station.GetProperty("path").GetString());
    }

    [Fact]
    public async Task A_locality_suggests_the_nearest_stations_and_is_cached()
    {
        await using var site = await Site.Start();

        using var first = JsonDocument.Parse((await site.Get("/v1/places?query=Urdinarrain")).Body);
        await site.Get("/v1/places?query=urdinarrain");

        var place = first.RootElement.GetProperty("places")[0];
        Assert.Equal("Urdinarrain", place.GetProperty("name").GetString());
        var nearest = place.GetProperty("nearest")[0];
        Assert.Equal("ina-80", nearest.GetProperty("stationId").GetString());
        Assert.InRange(nearest.GetProperty("distanceKm").GetInt32(), 60, 90);
        Assert.Contains("GeoRef", first.RootElement.GetProperty("attribution").GetString());
        Assert.Equal(1, site.GeoRefRequests);
    }

    [Fact]
    public async Task Locality_search_fails_on_its_own()
    {
        await using var site = await Site.Start(geoRefDown: true);

        Assert.Equal(HttpStatusCode.ServiceUnavailable, (await site.Get("/v1/places?query=urdinarrain")).Status);
        Assert.Equal(HttpStatusCode.OK, (await site.Get("/v1/overview")).Status);
        Assert.Equal(HttpStatusCode.BadRequest, (await site.Get("/v1/places?query=a")).Status);
    }

    // A browser would honour it and show old heights without saying the server is gone.
    [Theory]
    [InlineData("/v1/overview")]
    [InlineData("/rio/uruguay/colon")]
    public async Task Browsers_are_never_told_they_may_show_an_old_answer(string path)
    {
        await using var site = await Site.Start();
        Assert.DoesNotContain("stale-while-revalidate", await site.CacheControl(path));
    }

    private static readonly DateTimeOffset Now = DateTimeOffset.Parse("2026-12-30T15:00:00Z");

    private sealed class Clock : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => Now;
    }

    private sealed class FakeIna(bool down) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request, CancellationToken cancellationToken)
        {
            if (down) return Task.FromResult(new HttpResponseMessage(HttpStatusCode.NotFound));
            var path = request.RequestUri!.AbsolutePath;
            var json = request.RequestUri.Query.Contains("estacion_id=") ? "[]"
                : path.EndsWith("/estaciones") ? """
                  [{"id":80,"nombre":"Colón","rio":"URUGUAY","public":true,"geom":{"coordinates":[-58.14,-32.22]}},
                   {"id":29,"nombre":"Paraná","rio":"PARANAINF","public":true,"geom":{"coordinates":[-60.5,-31.7]}},
                   {"id":9999,"nombre":"X<script>alert(1)</script>","rio":"URUGUAY","public":true,"geom":{"coordinates":[-57,-28]}}]
                  """
                : path.EndsWith("/series") ? """
                  [{"id":80,"estacion":{"id":80}},{"id":29,"estacion":{"id":29}},{"id":9999,"estacion":{"id":9999}}]
                  """
                : """
                  [{"series_id":80,"timestart":"2026-12-29T14:00:00Z","valor":1.89},
                   {"series_id":80,"timestart":"2026-12-30T14:00:00Z","valor":2.00},
                   {"series_id":29,"timestart":"2026-12-30T14:00:00Z","valor":3.00},
                   {"series_id":9999,"timestart":"2026-12-30T14:00:00Z","valor":1.00}]
                  """;
            return Json(json);
        }
    }

    private sealed class FakeGeoRef(bool down) : HttpMessageHandler
    {
        public int Requests;

        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Requests++;
            return down ? Task.FromResult(new HttpResponseMessage(HttpStatusCode.NotFound)) : Json("""
                {"inicio":0,"cantidad":1,"total":1,"localidades":[{"id":"30056110","nombre":"Urdinarrain",
                  "categoria":"Localidad simple","provincia":{"id":"30","nombre":"Entre Ríos"},
                  "centroide":{"lat":-32.69,"lon":-58.89}}]}
                """);
        }
    }

    private static Task<HttpResponseMessage> Json(string json) =>
        Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent(json, Encoding.UTF8, "application/json")
        });

    private sealed class Site(WebApplication app, HttpClient client, FakeGeoRef geoRef, string root)
        : IAsyncDisposable
    {
        public int GeoRefRequests => geoRef.Requests;

        public static async Task<Site> Start(bool inaDown = false, bool geoRefDown = false)
        {
            var root = Directory.CreateTempSubdirectory("alertario-web-").FullName;
            File.WriteAllText(Path.Combine(root, "index.html"), """
                <!doctype html><html lang="es-AR"><head>
                <meta name="description" content="base" />
                <title>AlertaRío Argentina</title></head>
                <body><div id="app"></div></body></html>
                """);
            Directory.CreateDirectory(Path.Combine(root, "info"));
            foreach (var name in new[] { "como-leer-los-datos", "fuentes", "privacidad" })
                File.WriteAllText(Path.Combine(root, "info", name + ".html"), $"<p>{name}</p>");

            var clock = new Clock();
            var geoRef = new FakeGeoRef(geoRefDown);
            var app = ApiHost.Build(new WebApplicationOptions
            {
                EnvironmentName = "Production",
                ApplicationName = typeof(ApiHost).Assembly.GetName().Name
            }, builder =>
            {
                builder.Configuration["LiveData:Enabled"] = "true";
                builder.Configuration["Web:Root"] = root;
                builder.Configuration["Web:BaseUrl"] = "https://example.test";
            }, services =>
            {
                services.RemoveAll<TimeProvider>();
                services.AddSingleton<TimeProvider>(clock);
                services.RemoveAll<InaLiveSource>();
                services.AddSingleton(new InaLiveSource(new HttpClient(new FakeIna(inaDown)), clock));
                services.RemoveAll<GeoRefPlaceClient>();
                services.AddSingleton(new GeoRefPlaceClient(new HttpClient(geoRef)
                {
                    BaseAddress = new Uri("https://apis.datos.gob.ar/georef/api/v2.0/")
                }, clock));
            });
            app.Urls.Add("http://127.0.0.1:0");
            await app.StartAsync();
            var address = app.Services.GetRequiredService<IServer>().Features
                .Get<IServerAddressesFeature>()!.Addresses.Single();
            return new Site(app, new HttpClient { BaseAddress = new Uri(address) }, geoRef, root);
        }

        public async Task<(HttpStatusCode Status, string Body)> Get(string path)
        {
            using var response = await client.GetAsync(path);
            return (response.StatusCode, await response.Content.ReadAsStringAsync());
        }

        public async Task<string> CacheControl(string path)
        {
            using var response = await client.GetAsync(path);
            return response.Headers.CacheControl?.ToString() ?? "";
        }

        public async ValueTask DisposeAsync()
        {
            client.Dispose();
            await app.DisposeAsync();
            try { Directory.Delete(root, true); }
            catch (IOException) { /* The file provider may still hold the folder. */ }
        }
    }
}
