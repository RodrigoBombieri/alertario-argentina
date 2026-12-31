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

// Cases that could mislead someone during a flood.
public sealed class LiveSafetyTests
{
    private static readonly DateTimeOffset Start = DateTimeOffset.Parse("2026-12-30T15:00:00Z");

    [Fact]
    public async Task Without_alert_or_evacuation_levels_a_station_is_never_normal()
    {
        using var overview = await Overview(new Gauge(29, LowWater: 1m, Value: 4m),
            new Gauge(30, LowWater: 1m, Value: 0.5m));

        Assert.Equal("unrated", Station(overview, "ina-29").GetProperty("state").GetString());
        Assert.Equal("low", Station(overview, "ina-30").GetProperty("state").GetString());
    }

    [Fact]
    public async Task A_reading_older_than_36_hours_is_outdated_and_has_no_trend()
    {
        using var overview = await Overview(new Gauge(29, AgeHours: 40), new Gauge(30, AgeHours: 30));

        var old = Station(overview, "ina-29");
        Assert.Equal("outdated", old.GetProperty("state").GetString());
        Assert.Equal(JsonValueKind.Null, old.GetProperty("change24h").ValueKind);
        Assert.NotEqual("outdated", Station(overview, "ina-30").GetProperty("state").GetString());
    }

    [Fact]
    public async Task A_copy_older_than_three_hours_is_marked_stale()
    {
        var clock = new Clock();
        var ina = new FakeIna([new Gauge(29)]);
        await using var api = await Api.Start(ina, clock);

        using var fresh = await api.Json("/v1/overview");
        ina.Down = true;
        clock.Now = Start.AddHours(5);
        using var stale = await api.Json("/v1/overview");

        Assert.False(fresh.RootElement.GetProperty("stale").GetBoolean());
        Assert.True(stale.RootElement.GetProperty("stale").GetBoolean());
    }

    // 5430 is a reservoir: its level follows the dam, not a flood.
    [Fact]
    public async Task Ranking_only_takes_listed_stations_and_reports_the_weekly_peak()
    {
        await using var api = await Api.Start(
            new FakeIna([new Gauge(80, Weekly: true), new Gauge(5430, Weekly: true)]), new Clock());

        using var ranking = await api.Json("/v1/rankings/rises");

        var item = Assert.Single(ranking.RootElement.GetProperty("items").EnumerateArray());
        Assert.Equal("ina-80", item.GetProperty("stationId").GetString());
        Assert.Equal(9m, item.GetProperty("peakValue").GetDecimal());
        Assert.Equal(DateTimeOffset.Parse("2026-12-27T03:00:00Z"),
            item.GetProperty("peakAt").GetDateTimeOffset());
    }

    private static async Task<JsonDocument> Overview(params Gauge[] gauges)
    {
        await using var api = await Api.Start(new FakeIna(gauges), new Clock());
        return await api.Json("/v1/overview");
    }

    private static JsonElement Station(JsonDocument overview, string id) =>
        overview.RootElement.GetProperty("stations").EnumerateArray()
            .Single(item => item.GetProperty("stationId").GetString() == id);

    private sealed record Gauge(int Id, decimal Value = 2m, decimal? LowWater = null,
        int AgeHours = 1, bool Weekly = false);

    private sealed class Clock : TimeProvider
    {
        public DateTimeOffset Now = Start;
        public override DateTimeOffset GetUtcNow() => Now;
    }

    private sealed class FakeIna(IReadOnlyList<Gauge> gauges) : HttpMessageHandler
    {
        public bool Down;

        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request, CancellationToken cancellationToken)
        {
            if (Down) return Task.FromResult(new HttpResponseMessage(HttpStatusCode.NotFound));
            var path = request.RequestUri!.AbsolutePath;
            // No automatic sensors in these cases.
            var json = request.RequestUri.Query.Contains("estacion_id=") ? "[]"
                : path.EndsWith("/estaciones") ? List(gauges.Select(gauge => FormattableString.Invariant(
                    $$$"""{"id":{{{gauge.Id}}},"nombre":"E{{{gauge.Id}}}","rio":"URUGUAY","public":true,"nivel_aguas_bajas":{{{gauge.LowWater?.ToString(System.Globalization.CultureInfo.InvariantCulture) ?? "null"}}},"geom":{"coordinates":[-58,-31]}}""")))
                : path.EndsWith("/series") ? List(gauges.Select(gauge =>
                    $$$"""{"id":{{{gauge.Id}}},"estacion":{"id":{{{gauge.Id}}}}}"""))
                : List(gauges.SelectMany(Readings));
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(json, Encoding.UTF8, "application/json")
            });
        }

        private static string List(IEnumerable<string> items) => "[" + string.Join(',', items) + "]";

        // Weekly gauges climb to 9 m on the 27th and then recede.
        private static IEnumerable<string> Readings(Gauge gauge)
        {
            var readings = gauge.Weekly
                ? new[] { (23, 3m), (24, 4m), (25, 6m), (26, 8m), (27, 9m), (28, 8m), (29, 7m), (30, 6m) }
                    .Select(item => (At: new DateTimeOffset(2026, 12, item.Item1, 3, 0, 0, TimeSpan.Zero), Value: item.Item2))
                : [(Start.AddHours(-gauge.AgeHours - 24), gauge.Value - 0.11m), (Start.AddHours(-gauge.AgeHours), gauge.Value)];
            return readings.Select(reading => FormattableString.Invariant(
                $$"""{"series_id":{{gauge.Id}},"timestart":"{{reading.At.UtcDateTime:yyyy-MM-ddTHH:mm:ss}}Z","valor":{{reading.Value}}}"""));
        }
    }

    private sealed class Api(WebApplication app, HttpClient client) : IAsyncDisposable
    {
        public static async Task<Api> Start(HttpMessageHandler ina, TimeProvider clock)
        {
            var app = ApiHost.Build(new WebApplicationOptions
            {
                EnvironmentName = "Production",
                ApplicationName = typeof(ApiHost).Assembly.GetName().Name
            }, builder => builder.Configuration["LiveData:Enabled"] = "true",
                services =>
                {
                    services.RemoveAll<TimeProvider>();
                    services.AddSingleton(clock);
                    services.RemoveAll<InaLiveSource>();
                    services.AddSingleton(new InaLiveSource(new HttpClient(ina), clock));
                });
            app.Urls.Add("http://127.0.0.1:0");
            await app.StartAsync();
            var address = app.Services.GetRequiredService<IServer>().Features
                .Get<IServerAddressesFeature>()!.Addresses.Single();
            return new Api(app, new HttpClient { BaseAddress = new Uri(address) });
        }

        public async Task<JsonDocument> Json(string path) =>
            JsonDocument.Parse(await client.GetStringAsync(path));

        public async ValueTask DisposeAsync()
        {
            client.Dispose();
            await app.DisposeAsync();
        }
    }
}
