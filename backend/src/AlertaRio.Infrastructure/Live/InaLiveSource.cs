using System.Globalization;
using System.Text.Json;
using AlertaRio.Infrastructure.Providers;

namespace AlertaRio.Infrastructure.Live;

public sealed record LiveReading(DateTimeOffset ObservedAt, decimal Value, DateTimeOffset? UpdatedAt);

public sealed record SecondaryReading(DateOnly Date, decimal Value);

// The same place as measured by another organisation. Shown apart, never merged.
public sealed record SecondarySource(
    string Name, string Url, IReadOnlyList<SecondaryReading> Readings);

public sealed record LiveStation(
    int ExternalId, int ExternalSeriesId, string Name, string River, string Province,
    double Latitude, double Longitude, decimal? AlertLevel, decimal? EvacuationLevel,
    decimal? LowWaterLevel, IReadOnlyList<LiveReading> Readings)
{
    public string Source { get; init; } = "Prefectura Naval Argentina";
    public SecondarySource? Secondary { get; init; }
    public string Id => $"ina-{ExternalId}";
    public string SeriesId => $"ina-series-{ExternalSeriesId}";
}

public sealed record LiveSnapshot(DateTimeOffset FetchedAt, IReadOnlyList<LiveStation> Stations);

// Reads the Prefectura gauge network through the public INA A5 API: three requests
// for every station at once, cached for an hour. INA states that real-time data is
// neither checked nor validated.
public sealed class InaLiveSource(
    HttpClient client, TimeProvider clock, ProvincialLevelsClient? provincial = null) : IDisposable
{
    private const string Base = "https://alerta.ina.gob.ar/a5/obs/puntual/";
    private const int MaxBytes = 16 * 1024 * 1024;
    private static readonly TimeSpan Lifetime = TimeSpan.FromHours(1);
    // A station silent for longer than this has no current level.
    public static readonly TimeSpan OutdatedAfter = TimeSpan.FromHours(36);
    // A copy of all the data older than this must be announced.
    public static readonly TimeSpan StaleAfter = TimeSpan.FromHours(3);
    private static readonly TimeSpan RetryAfterFailure = TimeSpan.FromMinutes(2);
    private readonly SemaphoreSlim gate = new(1, 1);
    private LiveSnapshot? snapshot;
    private DateTimeOffset nextAttempt = DateTimeOffset.MinValue;

    // Returns the last good copy while the provider fails.
    public async Task<LiveSnapshot> GetAsync(CancellationToken cancellationToken = default)
    {
        await gate.WaitAsync(cancellationToken);
        try
        {
            var now = clock.GetUtcNow();
            if (snapshot is not null && now < nextAttempt) return snapshot;
            if (now < nextAttempt)
                throw new ProviderFetchException(ProviderFetchFailure.Network,
                    "INA was unavailable a moment ago.");
            try
            {
                // The download is shared, so one cancelled request must not abort it.
                snapshot = await FetchAsync(now, CancellationToken.None);
                nextAttempt = now + Lifetime;
            }
            catch (ProviderFetchException) when (snapshot is not null)
            {
                nextAttempt = now + RetryAfterFailure;
            }
            catch (ProviderFetchException)
            {
                nextAttempt = now + TimeSpan.FromSeconds(15);
                throw;
            }
            return snapshot;
        }
        finally
        {
            gate.Release();
        }
    }

    private async Task<LiveSnapshot> FetchAsync(DateTimeOffset now, CancellationToken token)
    {
        try
        {
            var stationsJson = await GetJsonAsync("estaciones?tabla=alturas_prefe", token);
            var seriesJson = await GetJsonAsync(
                "series?tabla_id=alturas_prefe&var_id=2&proc_id=1", token);
            var seriesByStation = ParseSeries(seriesJson);
            if (seriesByStation.Count == 0) throw Schema("INA returned no height series.");

            var observationsJson = await GetJsonAsync(
                "observaciones?tipo=puntual&series_id=" +
                string.Join(',', seriesByStation.Values) +
                $"&timestart={Stamp(now.AddDays(-31))}&timeend={Stamp(now)}", token);
            var stations = Parse(stationsJson, seriesByStation, observationsJson, now).ToList();
            stations.AddRange(await FetchSensorsAsync(now, token));
            if (provincial is not null)
                await AddProvincialAsync(stations, provincial, token);
            return new LiveSnapshot(now,
                stations.OrderBy(station => station.Name, StringComparer.Ordinal).ToArray());
        }
        catch (Exception exception) when (exception is JsonException or
            KeyNotFoundException or InvalidOperationException or FormatException)
        {
            throw Schema("INA response schema changed.", exception);
        }
    }

    // Automatic gauges on the Gualeguay river (network "sat2"), which Prefectura
    // only covers at its mouth. A failure here must not hide the other stations.
    private static readonly int[] SensorStations = [2203, 2205, 2853, 6647];

    private async Task<IReadOnlyList<LiveStation>> FetchSensorsAsync(
        DateTimeOffset now, CancellationToken token)
    {
        try
        {
            var seriesJson = await GetJsonAsync(
                $"series?estacion_id={string.Join(',', SensorStations)}&var_id=2&proc_id=1", token);
            var series = ParseSeries(seriesJson);
            if (series.Count == 0) return [];
            var observationsJson = await GetJsonAsync(
                "observaciones?tipo=puntual&series_id=" + string.Join(',', series.Values) +
                $"&timestart={Stamp(now.AddDays(-31))}&timeend={Stamp(now)}", token);
            return ParseSensors(seriesJson, observationsJson, now);
        }
        catch (Exception exception) when (exception is ProviderFetchException or JsonException or
            KeyNotFoundException or InvalidOperationException or FormatException)
        {
            return [];
        }
    }

    internal static IReadOnlyList<LiveStation> ParseSensors(
        string seriesJson, string observationsJson, DateTimeOffset now)
    {
        var readings = ParseReadings(observationsJson, now);
        using var document = JsonDocument.Parse(seriesJson);
        var result = new List<LiveStation>();
        foreach (var row in Rows(document, "rows").EnumerateArray())
        {
            var station = row.GetProperty("estacion");
            var series = row.GetProperty("id").GetInt32();
            if (!station.GetProperty("public").GetBoolean() ||
                !readings.TryGetValue(series, out var values)) continue;
            var coordinates = station.GetProperty("geom").GetProperty("coordinates");
            var name = Text(station, "nombre").Replace("Gualeguay - ", "").Replace(" RP22", "");
            result.Add(new LiveStation(station.GetProperty("id").GetInt32(), series,
                $"{name} (sensor)", "Gualeguay", "Entre Ríos",
                coordinates[1].GetDouble(), coordinates[0].GetDouble(),
                Level(station, "nivel_alerta"), Level(station, "nivel_evacuacion"),
                Level(station, "nivel_aguas_bajas"), WithoutSpikes(values.Values.ToArray()))
            { Source = "Sensor automático de la Red Hidrológica Nacional" });
        }
        return result;
    }

    // Drops a lone reading that jumps more than half a metre and comes straight back.
    private static IReadOnlyList<LiveReading> WithoutSpikes(IReadOnlyList<LiveReading> readings) =>
        readings.Where((reading, index) =>
        {
            if (index == 0 || index == readings.Count - 1) return true;
            var before = reading.Value - readings[index - 1].Value;
            var after = reading.Value - readings[index + 1].Value;
            return !(Math.Abs(before) > 0.5m && Math.Abs(after) > 0.5m && before * after > 0);
        }).ToArray();

    private static async Task AddProvincialAsync(List<LiveStation> stations,
        ProvincialLevelsClient provincial, CancellationToken token)
    {
        // INA station identifiers: Puerto Ruiz (Prefectura) and Rosario del Tala (sensor).
        foreach (var (code, stationId) in new[] { ("PR", 46), ("RT", 2203) })
        {
            var index = stations.FindIndex(item => item.ExternalId == stationId);
            if (index < 0) continue;
            var secondary = await provincial.GetAsync(code, token);
            if (secondary is not null)
                stations[index] = stations[index] with { Secondary = secondary };
        }
    }

    private static Dictionary<int, SortedDictionary<DateTimeOffset, LiveReading>> ParseReadings(
        string observationsJson, DateTimeOffset now)
    {
        var readings = new Dictionary<int, SortedDictionary<DateTimeOffset, LiveReading>>();
        using var observations = JsonDocument.Parse(observationsJson);
        foreach (var row in Rows(observations, "rows").EnumerateArray())
        {
            if (!row.GetProperty("valor").TryGetDecimalOrNull(out var value) ||
                value is < -20 or > 100) continue;
            var at = row.GetProperty("timestart").GetDateTimeOffset();
            if (at > now) continue;
            var series = row.GetProperty("series_id").GetInt32();
            if (!readings.TryGetValue(series, out var list))
                readings[series] = list = [];
            DateTimeOffset? updated = row.TryGetProperty("timeupdate", out var field) &&
                field.ValueKind == JsonValueKind.String ? field.GetDateTimeOffset() : null;
            list[at] = new LiveReading(at, Math.Round(value, 2), updated);
        }
        return readings;
    }

    private Task<string> GetJsonAsync(string relative, CancellationToken token) =>
        ProviderJsonTransport.GetAsync(client, new Uri(Base + relative), token, MaxBytes);

    private static string Stamp(DateTimeOffset value) => value.UtcDateTime.ToString(
        "yyyy-MM-ddTHH:mm:ss'Z'", CultureInfo.InvariantCulture);

    private static ProviderFetchException Schema(string message, Exception? inner = null) =>
        new(ProviderFetchFailure.SchemaMismatch, message, innerException: inner);

    private static JsonElement Rows(JsonDocument document, string wrapper) =>
        document.RootElement.ValueKind == JsonValueKind.Array
            ? document.RootElement
            : document.RootElement.GetProperty(wrapper);

    internal static Dictionary<int, int> ParseSeries(string json)
    {
        using var document = JsonDocument.Parse(json);
        var result = new Dictionary<int, int>();
        foreach (var row in Rows(document, "rows").EnumerateArray())
            result[row.GetProperty("estacion").GetProperty("id").GetInt32()] =
                row.GetProperty("id").GetInt32();
        return result;
    }

    internal static IReadOnlyList<LiveStation> Parse(
        string stationsJson, IReadOnlyDictionary<int, int> seriesByStation,
        string observationsJson, DateTimeOffset now)
    {
        var readings = ParseReadings(observationsJson, now);

        using var document = JsonDocument.Parse(stationsJson);
        var result = new List<LiveStation>();
        foreach (var row in Rows(document, "estaciones").EnumerateArray())
        {
            var id = row.GetProperty("id").GetInt32();
            if (!row.GetProperty("public").GetBoolean() ||
                !seriesByStation.TryGetValue(id, out var series) ||
                !readings.TryGetValue(series, out var values)) continue;
            var coordinates = row.GetProperty("geom").GetProperty("coordinates");
            result.Add(new LiveStation(id, series,
                Text(row, "nombre"), RiverName(Text(row, "rio")), ProvinceName(Text(row, "provincia")),
                coordinates[1].GetDouble(), coordinates[0].GetDouble(),
                Level(row, "nivel_alerta"), Level(row, "nivel_evacuacion"),
                Level(row, "nivel_aguas_bajas"), values.Values.ToArray()));
        }
        return result.OrderBy(station => station.Name, StringComparer.Ordinal).ToArray();
    }

    private static string Text(JsonElement row, string name) =>
        row.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String
            ? value.GetString()!.Trim() : "";

    private static decimal? Level(JsonElement row, string name) =>
        row.TryGetProperty(name, out var value) && value.TryGetDecimalOrNull(out var number) &&
        number > 0 ? number : null;

    private static string Title(string value) =>
        CultureInfo.GetCultureInfo("es-AR").TextInfo.ToTitleCase(value.ToLowerInvariant());

    private static string ProvinceName(string code) =>
        code.Replace(" ", "").ToUpperInvariant() switch
        {
            "" => "Sin provincia",
            "BUENOSAIRES" => "Buenos Aires",
            "ENTRERIOS" => "Entre Ríos",
            "SANTAFE" => "Santa Fe",
            _ => Title(code)
        };

    private static string RiverName(string code) => code.ToUpperInvariant() switch
    {
        "PARANAINF" => "Paraná Inferior",
        "PARANAMED" => "Paraná Medio y Alto",
        "PARANADELASPALMAS" => "Paraná de las Palmas",
        "PARANAGUAZU" => "Paraná Guazú",
        "PARANAIBICUY" => "Paraná Ibicuy",
        "PARAGUAY" => "Paraguay",
        "URUGUAY" => "Uruguay",
        "IGUAZU" => "Iguazú",
        "LUJAN" => "Luján",
        "RIODELAPLATA" => "Río de la Plata",
        "SANJAVIER" => "San Javier",
        "CANALGAFOTRE" => "Canal Gafotre",
        "LATINTA" => "La Tinta",
        "CHANA" => "Chaná",
        _ => Title(code)
    };

    public void Dispose()
    {
        client.Dispose();
        gate.Dispose();
    }
}

internal static class JsonNumbers
{
    public static bool TryGetDecimalOrNull(this JsonElement element, out decimal value)
    {
        value = 0;
        return element.ValueKind == JsonValueKind.Number && element.TryGetDecimal(out value);
    }
}
