using AlertaRio.Infrastructure.Live;

namespace AlertaRio.Api.Features;

public sealed record OverviewStationDto(
    string StationId, string SeriesId, string Name, string River, string Province,
    double Latitude, double Longitude, decimal Value, DateTimeOffset ObservedAt,
    decimal? Change24h, decimal? AlertLevel, decimal? EvacuationLevel, string State,
    IReadOnlyList<decimal> Trend, string Source, SecondarySource? Secondary, RiseRateDto? Rate);

// How fast the level moved, and over how many hours that was measured.
public sealed record RiseRateDto(decimal CmPerHour, int Hours);

public sealed record OverviewDto(
    DateTimeOffset FetchedAt, IReadOnlyList<OverviewStationDto> Stations);

// Everything the web home page and map need, in one response.
internal static class LiveOverview
{
    public static OverviewDto Build(LiveSnapshot snapshot, DateTimeOffset now) =>
        new(snapshot.FetchedAt, snapshot.Stations.Select(station =>
        {
            var latest = station.Readings[^1];
            var daily = RiseRanking.DailyMedians(station.Readings
                .Select(item => (item.ObservedAt, item.Value))).TakeLast(14).ToArray();
            var dayBefore = station.Readings.LastOrDefault(item =>
                item.ObservedAt <= latest.ObservedAt.AddHours(-23.5) &&
                item.ObservedAt >= latest.ObservedAt.AddHours(-24.5));
            var state = now - latest.ObservedAt > TimeSpan.FromHours(48) ? "outdated"
                : latest.Value >= station.EvacuationLevel ? "evacuation"
                : latest.Value >= station.AlertLevel ? "alert"
                : latest.Value <= station.LowWaterLevel ? "low"
                : station is { AlertLevel: null, EvacuationLevel: null, LowWaterLevel: null } ? "unrated"
                : "normal";
            return new OverviewStationDto(station.Id, station.SeriesId, station.Name,
                station.River, station.Province, station.Latitude, station.Longitude,
                latest.Value, latest.ObservedAt,
                dayBefore is null ? null : latest.Value - dayBefore.Value,
                station.AlertLevel, station.EvacuationLevel, state,
                daily.Select(point => point.Value).ToArray(), station.Source,
                station.Secondary, state == "outdated" ? null : Rate(station.Readings));
        }).ToArray());

    // Prefers a reading about six hours old; scales read once a day fall back to 24 hours.
    private static RiseRateDto? Rate(IReadOnlyList<LiveReading> readings)
    {
        var latest = readings[^1];
        foreach (var (target, from, to) in new[] { (6d, 3d, 9d), (24d, 18d, 30d) })
        {
            var reference = readings
                .Select(item => (Item: item, Hours: (latest.ObservedAt - item.ObservedAt).TotalHours))
                .Where(item => item.Hours >= from && item.Hours <= to)
                .OrderBy(item => Math.Abs(item.Hours - target))
                .FirstOrDefault();
            if (reference.Item is not null)
                return new RiseRateDto(Math.Round(
                    (latest.Value - reference.Item.Value) * 100 / (decimal)reference.Hours, 1),
                    (int)Math.Round(reference.Hours));
        }
        return null;
    }
}
