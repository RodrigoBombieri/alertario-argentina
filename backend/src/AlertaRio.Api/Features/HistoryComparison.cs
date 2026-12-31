using AlertaRio.Infrastructure.Live;

namespace AlertaRio.Api.Features;

public sealed record SameDayDto(int Year, decimal? Value);

public sealed record ComparisonDto(
    int Since, int Years, int Below, DailyLevel Max, DailyLevel Min,
    DateOnly Date, IReadOnlyList<SameDayDto> SameDay);

// How today's measurement compares with the daily record of the same gauge.
internal static class HistoryComparison
{
    private const int SeasonDays = 7;

    public static ComparisonDto? Build(IReadOnlyList<DailyLevel> days, DateOnly today, decimal value)
    {
        if (days.Count == 0) return null;
        // One mean per earlier year, over the week before and after this date.
        var seasons = Enumerable.Range(days[0].Date.Year, Math.Max(today.Year - days[0].Date.Year, 0))
            .Select(year =>
            {
                var middle = today.AddYears(year - today.Year);
                var near = days.Where(day => Math.Abs(day.Date.DayNumber - middle.DayNumber) <= SeasonDays)
                    .ToArray();
                return near.Length == 0 ? (decimal?)null : near.Average(day => day.Value);
            })
            .OfType<decimal>()
            .ToArray();
        var byDate = days.ToDictionary(day => day.Date, day => day.Value);
        var sameDay = Enumerable.Range(today.Year - 10, 10)
            .Select(year => new SameDayDto(year,
                byDate.TryGetValue(today.AddYears(year - today.Year), out var level) ? level : null))
            .ToArray();
        return new ComparisonDto(days[0].Date.Year, seasons.Length, seasons.Count(mean => mean < value),
            days.MaxBy(day => day.Value)!, days.MinBy(day => day.Value)!, today, sameDay);
    }
}
