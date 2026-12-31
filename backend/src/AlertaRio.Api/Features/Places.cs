using AlertaRio.Infrastructure.Live;
using AlertaRio.Infrastructure.Providers;

namespace AlertaRio.Api.Features;

public sealed record NearbyStationDto(
    string StationId, string Path, string Name, string River, int DistanceKm);

public sealed record PlaceDto(
    string Name, string Province, IReadOnlyList<NearbyStationDto> Nearest);

public sealed record PlacesDto(string Attribution, IReadOnlyList<PlaceDto> Places);

// Localities and the stations closest to them. Closeness is a straight line: it does
// not say that the river measured there affects the locality.
internal static class Places
{
    private const string Attribution = "Localidades: GeoRef (datos.gob.ar), CC BY 4.0";

    public static PlacesDto Build(IReadOnlyList<GeoRefLocalityCandidate> localities,
        LiveSnapshot snapshot, DateTimeOffset now)
    {
        var current = snapshot.Stations
            .Where(station => now - station.Readings[^1].ObservedAt <= InaLiveSource.OutdatedAfter)
            .ToArray();
        var places = localities
            .Where(place => place.Latitude is not null && place.Longitude is not null)
            .DistinctBy(place => (place.Name, place.ProvinceName))
            .Take(3)
            .Select(place => new PlaceDto(place.Name, place.ProvinceName, current
                .Select(station => (Station: station, Km: StationContext.Distance(
                    place.Latitude!.Value, place.Longitude!.Value, station.Latitude, station.Longitude)))
                .OrderBy(item => item.Km)
                .Take(3)
                .Select(item => new NearbyStationDto(item.Station.Id,
                    StationPaths.For(item.Station.Id, item.Station.Name, item.Station.River),
                    item.Station.Name, StationPaths.River(item.Station.River).River,
                    (int)Math.Round(item.Km)))
                .ToArray()))
            .ToArray();
        return new PlacesDto(Attribution, places);
    }
}
