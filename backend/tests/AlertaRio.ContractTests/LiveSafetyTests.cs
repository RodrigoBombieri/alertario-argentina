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

    [Fact]
    public async Task The_official_forecast_is_served_as_published_and_only_where_it_exists()
    {
        await using var api = await Api.Start(
            new FakeIna([new Gauge(29), new Gauge(30), new Gauge(80)]), new Clock());

        using var overview = await api.Json("/v1/overview");
        using var forecast = await api.Json("/v1/stations/ina-29/forecast");
        using var missing = await api.Json("/v1/stations/ina-30/forecast");

        Assert.True(Station(overview, "ina-29").GetProperty("hasForecast").GetBoolean());
        Assert.False(Station(overview, "ina-80").GetProperty("hasForecast").GetBoolean());
        Assert.Equal(DateTimeOffset.Parse("2026-12-29T03:00:00Z"),
            forecast.RootElement.GetProperty("issuedAt").GetDateTimeOffset());
        // The point at the time of issue is the measurement, not a forecast.
        var point = Assert.Single(forecast.RootElement.GetProperty("points").EnumerateArray());
        Assert.Equal(6.3m, point.GetProperty("value").GetDecimal());
        Assert.Equal(5.8m, point.GetProperty("low").GetDecimal());
        Assert.Equal(6.6m, point.GetProperty("high").GetDecimal());
        // Santa Fe has forecasts, but this run did not include it.
        Assert.Equal(JsonValueKind.Null, missing.RootElement.GetProperty("issuedAt").ValueKind);
        await Assert.ThrowsAsync<HttpRequestException>(() => api.Json("/v1/stations/ina-80/forecast"));
    }

    // Sixteen late Decembers: thirteen at 1 m and the last three at 3 m. Today it reads 2 m.
    [Fact]
    public async Task Today_is_compared_with_the_same_season_of_earlier_years()
    {
        await using var api = await Api.Start(new FakeIna([new Gauge(29), new Gauge(76)]), new Clock());

        using var history = await api.Json("/v1/stations/ina-29/comparison");
        var root = history.RootElement;

        Assert.Equal(2010, root.GetProperty("since").GetInt32());
        Assert.Equal(16, root.GetProperty("years").GetInt32());
        Assert.Equal(13, root.GetProperty("below").GetInt32());
        // A lone 9 m between two days at 1 m is a typing error, not a record.
        Assert.Equal(3m, root.GetProperty("max").GetProperty("value").GetDecimal());
        var sameDay = root.GetProperty("sameDay").EnumerateArray().ToArray();
        Assert.Equal(10, sameDay.Length);
        Assert.Equal(2016, sameDay[0].GetProperty("year").GetInt32());
        Assert.Equal(JsonValueKind.Null,
            sameDay.Single(item => item.GetProperty("year").GetInt32() == 2018).GetProperty("value").ValueKind);
        // Federación's scale is not confirmed, so it is not compared.
        await Assert.ThrowsAsync<HttpRequestException>(() => api.Json("/v1/stations/ina-76/comparison"));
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
            if (path.EndsWith("/corridas/last")) return Task.FromResult(Ok(Run));
            var query = request.RequestUri.Query;
            if (query.Contains("var_id=39")) return Task.FromResult(Ok("""[{"id":9029}]"""));
            if (query.Contains("series_id=9029&")) return Task.FromResult(Ok(Daily()));
            // No automatic sensors in these cases.
            var json = request.RequestUri.Query.Contains("estacion_id=") ? "[]"
                : path.EndsWith("/estaciones") ? List(gauges.Select(gauge => FormattableString.Invariant(
                    $$$"""{"id":{{{gauge.Id}}},"nombre":"E{{{gauge.Id}}}","rio":"URUGUAY","public":true,"nivel_aguas_bajas":{{{gauge.LowWater?.ToString(System.Globalization.CultureInfo.InvariantCulture) ?? "null"}}},"geom":{"coordinates":[-58,-31]}}""")))
                : path.EndsWith("/series") ? List(gauges.Select(gauge =>
                    $$$"""{"id":{{{gauge.Id}}},"estacion":{"id":{{{gauge.Id}}}}}"""))
                : List(gauges.SelectMany(Readings));
            return Task.FromResult(Ok(json));
        }

        private static string Daily()
        {
            var days = Enumerable.Range(2010, 16).Select(year =>
                (Date: new DateOnly(year, 12, year == 2018 ? 28 : 30), Value: year >= 2023 ? 3m : 1m))
                .Concat([(Date: new DateOnly(2012, 6, 1), Value: 1m), (Date: new DateOnly(2012, 6, 2), Value: 9m),
                    (Date: new DateOnly(2012, 6, 3), Value: 1m)])
                .OrderBy(day => day.Date);
            return List(days.Select(day => FormattableString.Invariant(
                $$"""{"timestart":"{{day.Date:yyyy-MM-dd}}T03:00:00Z","valor":{{day.Value}}}""")));
        }

        private static HttpResponseMessage Ok(string json) => new(HttpStatusCode.OK)
        {
            Content = new StringContent(json, Encoding.UTF8, "application/json")
        };

        // Series 3408 belongs to the Paraná port (station 29).
        private const string Run = """
            {"forecast_date":"2026-12-29T03:00:00Z","series":[{"series_id":3408,"pronosticos":[
            {"timestart":"2026-12-29T03:00:00Z","valor":5.71,"qualifier":"medio"},
            {"timestart":"2027-01-05T03:00:00Z","valor":6.3,"qualifier":"medio"},
            {"timestart":"2027-01-05T03:00:00Z","valor":5.8,"qualifier":"inferior"},
            {"timestart":"2027-01-05T03:00:00Z","valor":6.6,"qualifier":"superior"}]}]}
            """;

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
                    services.RemoveAll<InaContextSource>();
                    services.AddSingleton(new InaContextSource(new HttpClient(ina), clock));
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
