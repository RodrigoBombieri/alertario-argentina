using AlertaRio.Infrastructure.Live;

namespace AlertaRio.Api.Features;

public sealed record RainNearbyDto(
    string Name, int DistanceKm, decimal LastDay, DateTimeOffset LastDayAt, decimal Week);

public static class StationContext
{
    private const double MaxDistanceKm = 150;

    // Rivers that run north to south here, so "further north" means upstream.
    private static readonly string[] SouthwardRivers =
        ["Gualeguay", "Uruguay", "Paraná Inferior", "Paraguay"];

    public static IReadOnlyList<RainNearbyDto> RainUpstream(
        LiveStation station, IReadOnlyList<RainGauge> gauges) =>
        !SouthwardRivers.Contains(station.River) ? []
            : gauges.Where(gauge => gauge.Latitude >= station.Latitude - 0.1)
                .Select(gauge => (Gauge: gauge, Km: Distance(station, gauge)))
                .Where(item => item.Km <= MaxDistanceKm)
                .OrderBy(item => item.Km)
                .Take(6)
                .Select(item => new RainNearbyDto(item.Gauge.Name, (int)Math.Round(item.Km),
                    item.Gauge.LastDay, item.Gauge.LastDayAt, item.Gauge.Week))
                .ToArray();

    private static double Distance(LiveStation station, RainGauge gauge)
    {
        const double kmPerDegree = 111.2;
        var north = (gauge.Latitude - station.Latitude) * kmPerDegree;
        var east = (gauge.Longitude - station.Longitude) * kmPerDegree *
            Math.Cos(station.Latitude * Math.PI / 180);
        return Math.Sqrt(north * north + east * east);
    }
}
