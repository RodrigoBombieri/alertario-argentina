using AlertaRio.Application.Ports;
using AlertaRio.Application.PublicData;
using AlertaRio.Infrastructure.Live;

namespace AlertaRio.Api.Features;

// Largest rise of the last week, in Argentina time. It compares daily medians so
// that tides and sensor spikes do not count as floods. The window ends at local
// midnight (plus that reading), so it changes once a day.
internal static class RiseRanking
{
    private static readonly TimeSpan Argentina = TimeSpan.FromHours(-3);

    public static async Task<RiseRankingDto> BuildAsync(
        IPublicDataReader reader, IPersistedHistoryReader history, TimeProvider clock,
        int limit, CancellationToken cancellationToken)
    {
        var local = clock.GetUtcNow().ToOffset(Argentina);
        var to = new DateTimeOffset(local.Date, Argentina).ToUniversalTime();
        var from = to.AddDays(-7);
        var items = new List<RiseRankingItemDto>();

        foreach (var station in await reader.ListStationsAsync(500, cancellationToken))
        {
            if (reader is InaLiveReader && !RankedStations.Ids.Contains(station.Id)) continue;
            RiseRankingItemDto? best = null;
            foreach (var seriesId in station.SeriesIds)
            {
                var points = new List<HistoryPointDto>();
                DateTimeOffset? before = null;
                string? unit = null;
                do
                {
                    var page = await history.GetPageAsync(seriesId, from, to.AddMinutes(1),
                        before, 500, cancellationToken);
                    if (page is null) break;
                    unit = page.Unit;
                    points.AddRange(page.Points);
                    before = page.NextCursor is null ? null : points[^1].ObservedAt;
                } while (before is not null);

                // Only heights are ranked; discharge is a different variable.
                if (unit != "m") continue;
                // A station that stopped reporting has no current rise.
                if (!points.Any(point => point.ObservedAt >= to.AddDays(-2))) continue;
                var days = DailyMedians(points.Select(point => (point.ObservedAt, point.Value)))
                    .Select(day => new HistoryPointDto(day.At, day.Value)).ToArray();
                var rise = LargestRise(days);
                if (rise is not { } found) continue;
                var peak = days.MaxBy(day => day.Value)!;
                var value = found.To.Value - found.From.Value;
                if (best is null || value > best.Rise)
                    best = new RiseRankingItemDto(station.Id, station.Name,
                        station.RiverName, value, unit, found.From.Value,
                        found.From.ObservedAt, found.To.Value, found.To.ObservedAt,
                        peak.Value, peak.ObservedAt);
            }
            if (best is not null) items.Add(best);
        }

        return new RiseRankingDto(reader.IsSynthetic, from, to,
            items.OrderByDescending(item => item.Rise)
                .ThenBy(item => item.StationId, StringComparer.Ordinal)
                .Take(limit).ToArray());
    }

    // One value per local day, stamped with the last reading of that day.
    internal static IEnumerable<(DateTimeOffset At, decimal Value)> DailyMedians(
        IEnumerable<(DateTimeOffset At, decimal Value)> readings) =>
        readings.GroupBy(reading => reading.At.ToOffset(Argentina).Date)
            .OrderBy(day => day.Key)
            .Select(day =>
            {
                var values = day.Select(reading => reading.Value).Order().ToArray();
                var middle = values.Length / 2;
                var median = values.Length % 2 == 1
                    ? values[middle]
                    : (values[middle - 1] + values[middle]) / 2;
                return (day.Max(reading => reading.At), Math.Round(median, 2));
            });

    // Biggest increase from a low to a later high; null when the level never rose.
    internal static (HistoryPointDto From, HistoryPointDto To)? LargestRise(
        IEnumerable<HistoryPointDto> chronological)
    {
        HistoryPointDto? low = null;
        (HistoryPointDto From, HistoryPointDto To)? best = null;
        foreach (var point in chronological)
        {
            if (low is null || point.Value < low.Value) low = point;
            else if (point.Value - low.Value >
                     (best is { } current ? current.To.Value - current.From.Value : 0m))
                best = (low, point);
        }
        return best;
    }
}
