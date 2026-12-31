using AlertaRio.Application.Ports;
using AlertaRio.Application.PublicData;

namespace AlertaRio.Infrastructure.Live;

// Exposes the live INA snapshot through the same ports as the other data sources.
public sealed class InaLiveReader(InaLiveSource source, TimeProvider clock)
    : IPublicDataReader, IPersistedHistoryReader, IPersistedStationMapReader
{
    public const string SourceId = "ina-a5:alturas_prefe";

    public bool IsConfigured => true;
    public bool IsSynthetic => false;
    public bool IsCollecting => false;

    public async Task<bool> HasOfficialDataAsync(CancellationToken cancellationToken = default) =>
        (await source.GetAsync(cancellationToken)).Stations.Count > 0;

    public async Task<bool> CanReadSeriesAsync(string seriesId,
        CancellationToken cancellationToken = default) =>
        await BySeries(seriesId, cancellationToken) is not null;

    public async Task<IReadOnlyList<LocationDto>> SearchLocationsAsync(string query, int limit,
        CancellationToken cancellationToken = default) =>
        (await source.GetAsync(cancellationToken)).Stations
            .Where(station => Matches(station.Name, query) || Matches(station.River, query))
            .Take(limit).Select(Location).ToArray();

    public async Task<LocationDto?> GetLocationAsync(string id,
        CancellationToken cancellationToken = default)
    {
        var station = (await source.GetAsync(cancellationToken)).Stations
            .FirstOrDefault(item => $"{item.Id}-location" == id);
        return station is null ? null : Location(station);
    }

    public async Task<IReadOnlyList<StationDto>> GetStationsForLocationAsync(string locationId,
        CancellationToken cancellationToken = default) =>
        (await source.GetAsync(cancellationToken)).Stations
            .Where(item => $"{item.Id}-location" == locationId).Select(Station).ToArray();

    public async Task<IReadOnlyList<StationDto>> ListStationsAsync(int limit,
        CancellationToken cancellationToken = default) =>
        (await source.GetAsync(cancellationToken)).Stations.Take(limit).Select(Station).ToArray();

    public async Task<StationDto?> GetStationAsync(string id,
        CancellationToken cancellationToken = default)
    {
        var station = await ById(id, cancellationToken);
        return station is null ? null : Station(station);
    }

    public async Task<StationSummaryDto?> GetSummaryAsync(string stationId,
        CancellationToken cancellationToken = default)
    {
        var station = await ById(stationId, cancellationToken);
        if (station is null) return null;
        var latest = station.Readings[^1];
        var now = clock.GetUtcNow();
        var freshness = now - latest.ObservedAt <= InaLiveSource.OutdatedAfter ? "fresh" : "stale";
        var height = new MeasurementDto(station.SeriesId, latest.Value, "m", latest.ObservedAt,
            latest.UpdatedAt, now, "unvalidated", freshness, SourceId);
        int[] windows = [1, 3, 6, 12, 24];
        var changes = windows.Select(hours => Change(station, hours)).ToArray();
        var condition = latest.Value >= station.EvacuationLevel ? "aboveEvacuationThreshold"
            : latest.Value >= station.AlertLevel ? "aboveAlertThreshold"
            : "noNotableChange";
        var thresholds = new[]
            {
                ("alert", station.AlertLevel), ("evacuation", station.EvacuationLevel)
            }
            .Where(item => item.Item2 is not null)
            .Select(item => new ThresholdDto($"{station.Id}-{item.Item1}", item.Item2!.Value, "m",
                "Prefectura Naval Argentina (catálogo INA)", "escala local", now, "unverified"))
            .ToArray();
        return new StationSummaryDto(station.Id, now, false, height, null, "noApprovedSeries",
            changes, freshness, condition, thresholds, [],
            new NoticeCoverageDto("notConfigured", null), "ina-live-v1",
            latest.ObservedAt.UtcDateTime.ToString("O"));
    }

    private static ChangeDto Change(LiveStation station, int hours)
    {
        var latest = station.Readings[^1];
        var target = latest.ObservedAt.AddHours(-hours);
        var reference = station.Readings.LastOrDefault(item =>
            item.ObservedAt <= target.AddMinutes(30) && item.ObservedAt >= target.AddMinutes(-30));
        if (reference is null)
            return new ChangeDto(hours, null, "m", null, null, "observedEndpoints", "unknown",
                "unavailable", "insufficientObservations");
        var delta = latest.Value - reference.Value;
        return new ChangeDto(hours, delta, "m", reference.ObservedAt,
            (int)(latest.ObservedAt - reference.ObservedAt).TotalSeconds, "observedEndpoints",
            delta > 0.02m ? "rising" : delta < -0.02m ? "falling" : "stable", "available", null);
    }

    public Task<NoticeListDto> GetNoticesForLocationAsync(string locationId,
        CancellationToken cancellationToken = default) =>
        Task.FromResult(new NoticeListDto(false, [],
            new NoticeCoverageDto("notConfigured", null)));

    public Task<IReadOnlyList<SourceDto>> ListSourcesAsync(
        CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<SourceDto>>([new SourceDto(SourceId,
            "Alturas hidrométricas de Prefectura Naval (API INA A5)", "observed",
            "Instituto Nacional del Agua · Prefectura Naval Argentina",
            "Sin licencia de redistribución confirmada", false)]);

    public async Task<SeriesHistoryDto?> GetRecentAsync(string seriesId,
        CancellationToken cancellationToken = default)
    {
        var station = await BySeries(seriesId, cancellationToken);
        if (station is null) return null;
        var from = clock.GetUtcNow().AddDays(-7);
        var points = station.Readings.Where(item => item.ObservedAt >= from)
            .TakeLast(2000).Select(Point).ToArray();
        return new SeriesHistoryDto(seriesId, "m", Cadence(station), clock.GetUtcNow(),
            false, false, points);
    }

    public async Task<SeriesHistoryPageDto?> GetPageAsync(string seriesId, DateTimeOffset from,
        DateTimeOffset to, DateTimeOffset? before, int limit,
        CancellationToken cancellationToken = default)
    {
        var station = await BySeries(seriesId, cancellationToken);
        if (station is null) return null;
        var ordered = station.Readings.Where(item => item.ObservedAt >= from &&
                item.ObservedAt < to && (before is null || item.ObservedAt < before))
            .Reverse().Take(limit + 1).ToArray();
        var hasMore = ordered.Length > limit;
        var points = ordered.Take(limit).Select(Point).ToArray();
        return new SeriesHistoryPageDto(seriesId, "m", Cadence(station), clock.GetUtcNow(),
            false, from, to,
            hasMore ? points[^1].ObservedAt.ToUniversalTime().ToString("O") : null, points);
    }

    public async Task<IReadOnlyList<StationMapPointDto>> GetStationsAsync(StationBoundingBox box,
        int limit, CancellationToken cancellationToken = default) =>
        (await source.GetAsync(cancellationToken)).Stations
            .Where(item => item.Longitude >= box.West && item.Longitude <= box.East &&
                item.Latitude >= box.South && item.Latitude <= box.North)
            .Take(limit)
            .Select(item => new StationMapPointDto(item.Id, item.Name, item.River,
                item.Longitude, item.Latitude, [item.Province], false))
            .ToArray();

    // Median spacing, so charts can tell a normal interval from a gap.
    private static int? Cadence(LiveStation station)
    {
        var gaps = station.Readings.Zip(station.Readings.Skip(1),
            (a, b) => (int)(b.ObservedAt - a.ObservedAt).TotalSeconds).Order().ToArray();
        return gaps.Length == 0 ? null : gaps[gaps.Length / 2];
    }

    private async Task<LiveStation?> ById(string id, CancellationToken token) =>
        (await source.GetAsync(token)).Stations.FirstOrDefault(item => item.Id == id);

    private async Task<LiveStation?> BySeries(string id, CancellationToken token) =>
        (await source.GetAsync(token)).Stations.FirstOrDefault(item => item.SeriesId == id);

    private static bool Matches(string value, string query) =>
        System.Globalization.CultureInfo.InvariantCulture.CompareInfo.IndexOf(value, query,
            System.Globalization.CompareOptions.IgnoreCase |
            System.Globalization.CompareOptions.IgnoreNonSpace) >= 0;

    private static LocationDto Location(LiveStation station) => new(
        $"{station.Id}-location", station.Name, station.Province, station.Province, false);

    private static StationDto Station(LiveStation station) => new(station.Id, station.Name,
        station.River, $"{station.Id}-location", SourceId, [station.SeriesId], false);

    private static HistoryPointDto Point(LiveReading item) =>
        new(item.ObservedAt, item.Value, item.UpdatedAt);
}
