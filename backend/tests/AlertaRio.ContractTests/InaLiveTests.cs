using System.Net;
using System.Text;
using AlertaRio.Infrastructure.Live;
using AlertaRio.Infrastructure.Providers;
using Xunit;

namespace AlertaRio.ContractTests;

public sealed class InaLiveTests
{
    private sealed class Clock : TimeProvider
    {
        public DateTimeOffset Now = DateTimeOffset.Parse("2026-12-30T15:00:00Z");
        public override DateTimeOffset GetUtcNow() => Now;
    }

    private sealed class FakeIna : HttpMessageHandler
    {
        public int Requests;
        public bool Down;

        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Requests++;
            if (Down) return Task.FromResult(new HttpResponseMessage(HttpStatusCode.NotFound));
            var path = request.RequestUri!.AbsolutePath;
            var query = request.RequestUri.Query;
            if (query.Contains("estacion_id="))
                return Json("""
                    {"rows":[{"id":6706,"estacion":{"id":2203,"nombre":"Gualeguay - Rosario del Tala",
                      "public":true,"nivel_alerta":7,"nivel_evacuacion":8.3,"nivel_aguas_bajas":null,
                      "geom":{"coordinates":[-59.07,-32.3]}}}]}
                    """);
            if (query.Contains("series_id=6706"))
                return Json("""
                    [{"series_id":6706,"timestart":"2026-12-30T09:00:00Z","valor":7.1},
                     {"series_id":6706,"timestart":"2026-12-30T10:00:00Z","valor":6.1},
                     {"series_id":6706,"timestart":"2026-12-30T11:00:00Z","valor":7.2}]
                    """);
            var json = path.EndsWith("/estaciones")
                ? """
                  [{"id":29,"nombre":"Paraná","rio":"PARANAINF","provincia":"ENTRE RIOS",
                    "public":true,"nivel_alerta":4.7,"nivel_evacuacion":5,
                    "nivel_aguas_bajas":null,"geom":{"coordinates":[-60.5,-31.7]}}]
                  """
                : path.EndsWith("/series")
                    ? """{"rows":[{"id":29,"estacion":{"id":29}}]}"""
                    : """
                      [{"series_id":29,"timestart":"2026-12-30T03:00:00Z","valor":4.81},
                       {"series_id":29,"timestart":"2026-12-29T03:00:00Z","valor":4.5},
                       {"series_id":29,"timestart":"2026-12-28T03:00:00Z","valor":null}]
                      """;
            return Json(json);
        }

        private static Task<HttpResponseMessage> Json(string json) =>
            Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(json, Encoding.UTF8, "application/json")
            });
    }

    private sealed class FakeProvince(string body) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request, CancellationToken cancellationToken) =>
            Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(body, Encoding.UTF8, "application/json")
            });
    }

    [Fact]
    public async Task Readings_are_cached_and_survive_a_provider_failure()
    {
        var clock = new Clock();
        var ina = new FakeIna();
        using var source = new InaLiveSource(new HttpClient(ina), clock);
        var reader = new InaLiveReader(source, clock);

        var summary = await reader.GetSummaryAsync("ina-29");
        Assert.Equal(4.81m, summary!.Height!.Value);
        Assert.False(summary.Synthetic);
        Assert.Equal("aboveAlertThreshold", summary.CalculatedCondition);
        Assert.Equal(0.31m, summary.Changes.Single(change => change.WindowHours == 24).Delta);
        var stations = (await source.GetAsync()).Stations;
        var station = Assert.Single(stations, item => item.Name == "Paraná");
        Assert.Equal(("Paraná Inferior", "Entre Ríos", 2),
            (station.River, station.Province, station.Readings.Count));
        Assert.Equal(5, ina.Requests);

        ina.Down = true;
        clock.Now = clock.Now.AddHours(2);
        Assert.Equal(2, (await source.GetAsync()).Stations.Count);
    }

    [Fact]
    public async Task Gualeguay_sensor_is_added_without_spikes_and_with_the_provincial_reading()
    {
        var province = new ProvincialLevelsClient(new HttpClient(new FakeProvince(
            """[{"f":"2026-12-30","v":"664"},{"f":"2026-12-29","v":"694"}]""")));
        using var source = new InaLiveSource(new HttpClient(new FakeIna()), new Clock(), province);

        var sensor = Assert.Single((await source.GetAsync()).Stations,
            item => item.River == "Gualeguay");

        Assert.Equal("Rosario del Tala (sensor)", sensor.Name);
        Assert.Equal([7.1m, 7.2m], sensor.Readings.Select(reading => reading.Value));
        Assert.Equal([6.94m, 6.64m], sensor.Secondary!.Readings.Select(reading => reading.Value));
    }

    [Fact]
    public async Task Records_keep_the_highest_reading_of_each_year_and_skip_typing_errors()
    {
        using var source = new InaContextSource(new HttpClient(new FakeProvince("""
            [{"valor":3.0,"timestart":"1992-06-01T03:00:00Z"},
             {"valor":6.9,"timestart":"1992-06-02T03:00:00Z"},
             {"valor":6.8,"timestart":"1992-06-03T03:00:00Z"},
             {"valor":2.0,"timestart":"2016-04-01T03:00:00Z"},
             {"valor":58,"timestart":"2016-04-02T03:00:00Z"},
             {"valor":2.1,"timestart":"2016-04-03T03:00:00Z"}]
            """)), new Clock());

        var records = await source.GetRecordsAsync(29, CancellationToken.None);

        Assert.Equal([(1992, 6.9m), (2016, 2.1m)], records!.Peaks.Select(peak => (peak.Year, peak.Value)));
        Assert.Equal(1992, records.Since.Year);
    }

    [Fact]
    public async Task Unreadable_provincial_page_is_ignored()
    {
        var province = new ProvincialLevelsClient(
            new HttpClient(new FakeProvince("<html>mantenimiento</html>")));

        Assert.Null(await province.GetAsync("RT", CancellationToken.None));
    }

    [Fact]
    public async Task First_failure_is_reported_instead_of_an_empty_list()
    {
        using var source = new InaLiveSource(
            new HttpClient(new FakeIna { Down = true }), new Clock());
        await Assert.ThrowsAsync<ProviderFetchException>(() => source.GetAsync());
    }
}
