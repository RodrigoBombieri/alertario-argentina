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
                .Select(gauge => (Gauge: gauge,
                    Km: Distance(station.Latitude, station.Longitude, gauge.Latitude, gauge.Longitude)))
                .Where(item => item.Km <= MaxDistanceKm)
                .OrderBy(item => item.Km)
                .Take(6)
                .Select(item => new RainNearbyDto(item.Gauge.Name, (int)Math.Round(item.Km),
                    item.Gauge.LastDay, item.Gauge.LastDayAt, item.Gauge.Week))
                .ToArray();

    // Straight-line kilometres, close enough at these distances.
    internal static double Distance(double fromLatitude, double fromLongitude,
        double toLatitude, double toLongitude)
    {
        const double kmPerDegree = 111.2;
        var north = (toLatitude - fromLatitude) * kmPerDegree;
        var east = (toLongitude - fromLongitude) * kmPerDegree *
            Math.Cos(fromLatitude * Math.PI / 180);
        return Math.Sqrt(north * north + east * east);
    }
}
