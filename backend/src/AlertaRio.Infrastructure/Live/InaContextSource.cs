using System.Collections.Concurrent;
using System.Globalization;
using System.Text.Json;
using AlertaRio.Infrastructure.Providers;

namespace AlertaRio.Infrastructure.Live;

public sealed record FloodPeak(int Year, decimal Value, DateTimeOffset At);
public sealed record StationRecords(DateTimeOffset Since, IReadOnlyList<FloodPeak> Peaks);
public sealed record RainGauge(
    string Name, double Latitude, double Longitude,
    decimal LastDay, DateTimeOffset LastDayAt, decimal Week);

// Slower data asked for one screen at a time: past floods of a station and recent rain.
public sealed class InaContextSource(HttpClient client, TimeProvider clock) : IDisposable
{
    private const string Base = "https://alerta.ina.gob.ar/a5/obs/puntual/";
    private const int MaxBytes = 32 * 1024 * 1024;
    private readonly SemaphoreSlim gate = new(1, 1);
    private readonly ConcurrentDictionary<int, (DateTimeOffset Until, StationRecords? Value)> records = new();
    private (DateTimeOffset Until, IReadOnlyList<RainGauge> Value)? rain;

    public async Task<StationRecords?> GetRecordsAsync(int seriesId, CancellationToken cancellationToken)
    {
        if (records.TryGetValue(seriesId, out var cached) && clock.GetUtcNow() < cached.Until)
            return cached.Value;
        await gate.WaitAsync(cancellationToken);
        try
        {
            var now = clock.GetUtcNow();
            if (records.TryGetValue(seriesId, out cached) && now < cached.Until) return cached.Value;
            var json = await GetAsync(
                $"observaciones?tipo=puntual&series_id={seriesId}&timestart=1980-01-01&timeend={Stamp(now)}",
                cancellationToken);
            var value = ParseRecords(json, now);
            records[seriesId] = (now.AddDays(1), value);
            return value;
        }
        finally
        {
            gate.Release();
        }
    }

    // Daily rain of the national network (RHN) across the Litoral, last seven days.
    public async Task<IReadOnlyList<RainGauge>> GetRainAsync(CancellationToken cancellationToken)
    {
        if (rain is { } cached && clock.GetUtcNow() < cached.Until) return cached.Value;
        await gate.WaitAsync(cancellationToken);
        try
        {
            var now = clock.GetUtcNow();
            if (rain is { } current && now < current.Until) return current.Value;
            var seriesJson = await GetAsync("series?var_id=1&geom=-62,-35,-53.5,-22", cancellationToken);
            var gauges = ParseGauges(seriesJson, now);
            IReadOnlyList<RainGauge> value = [];
            if (gauges.Count > 0)
            {
                var observationsJson = await GetAsync(
                    "observaciones?tipo=puntual&series_id=" + string.Join(',', gauges.Keys) +
                    $"&timestart={Stamp(now.AddDays(-7))}&timeend={Stamp(now)}", cancellationToken);
                value = ParseRain(gauges, observationsJson, now);
            }
            rain = (now.AddHours(3), value);
            return value;
        }
        finally
        {
            gate.Release();
        }
    }

    // The highest reading of each year. A lone jump of over 1.5 m is taken as a typing error.
    internal static StationRecords? ParseRecords(string json, DateTimeOffset now)
    {
        using var document = JsonDocument.Parse(json);
        var readings = new SortedDictionary<DateTimeOffset, decimal>();
        foreach (var row in Rows(document).EnumerateArray())
        {
            if (!row.GetProperty("valor").TryGetDecimalOrNull(out var value) ||
                value is < -20 or > 100) continue;
            var at = row.GetProperty("timestart").GetDateTimeOffset();
            if (at <= now) readings[at] = Math.Round(value, 2);
        }
        if (readings.Count == 0) return null;
        var points = readings.ToArray();
        var peaks = points.Where((point, index) =>
            {
                if (index == 0 || index == points.Length - 1) return true;
                var before = point.Value - points[index - 1].Value;
                var after = point.Value - points[index + 1].Value;
                return !(Math.Abs(before) > 1.5m && Math.Abs(after) > 1.5m && before * after > 0);
            })
            .GroupBy(point => point.Key.Year)
            .Select(year => year.MaxBy(point => point.Value))
            .Select(point => new FloodPeak(point.Key.Year, point.Value, point.Key))
            .OrderByDescending(peak => peak.Value)
            .ToArray();
        return new StationRecords(points[0].Key, peaks);
    }

    private static Dictionary<int, (string Name, double Latitude, double Longitude)> ParseGauges(
        string json, DateTimeOffset now)
    {
        using var document = JsonDocument.Parse(json);
        var gauges = new Dictionary<int, (string, double, double)>();
        foreach (var row in Rows(document).EnumerateArray())
        {
            var station = row.GetProperty("estacion");
            if (station.GetProperty("tabla").GetString() != "sat2" ||
                !station.GetProperty("public").GetBoolean() ||
                !row.TryGetProperty("date_range", out var range) ||
                range.ValueKind != JsonValueKind.Object ||
                !range.TryGetProperty("timeend", out var last) || last.ValueKind != JsonValueKind.String ||
                !last.TryGetDateTimeOffset(out var end) ||
                end < now.AddDays(-3)) continue;
            var coordinates = station.GetProperty("geom").GetProperty("coordinates");
            gauges[row.GetProperty("id").GetInt32()] = (station.GetProperty("nombre").GetString() ?? "",
                coordinates[1].GetDouble(), coordinates[0].GetDouble());
        }
        return gauges;
    }

    private static IReadOnlyList<RainGauge> ParseRain(
        Dictionary<int, (string Name, double Latitude, double Longitude)> gauges,
        string json, DateTimeOffset now)
    {
        using var document = JsonDocument.Parse(json);
        var days = new Dictionary<int, SortedDictionary<DateTimeOffset, decimal>>();
        foreach (var row in Rows(document).EnumerateArray())
        {
            if (!row.GetProperty("valor").TryGetDecimalOrNull(out var value) ||
                value is < 0 or > 600) continue;
            var at = row.GetProperty("timestart").GetDateTimeOffset();
            if (at > now) continue;
            var series = row.GetProperty("series_id").GetInt32();
            if (!days.TryGetValue(series, out var list)) days[series] = list = [];
            list[at] = value;
        }
        return days.Where(item => gauges.ContainsKey(item.Key)).Select(item =>
        {
            var gauge = gauges[item.Key];
            var latest = item.Value.Last();
            return new RainGauge(gauge.Name, gauge.Latitude, gauge.Longitude,
                latest.Value, latest.Key, item.Value.Values.Sum());
        }).ToArray();
    }

    private Task<string> GetAsync(string relative, CancellationToken cancellationToken) =>
        ProviderJsonTransport.GetAsync(client, new Uri(Base + relative), cancellationToken, MaxBytes);

    private static string Stamp(DateTimeOffset value) =>
        value.UtcDateTime.ToString("yyyy-MM-dd'T'HH:mm:ss'Z'", CultureInfo.InvariantCulture);

    private static JsonElement Rows(JsonDocument document) =>
        document.RootElement.ValueKind == JsonValueKind.Array
            ? document.RootElement : document.RootElement.GetProperty("rows");

    public void Dispose() => gate.Dispose();
}
