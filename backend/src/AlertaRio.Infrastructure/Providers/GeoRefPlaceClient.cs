using System.Collections.Concurrent;
using System.Text.Json;

namespace AlertaRio.Infrastructure.Providers;

// Finds Argentine localities by name in GeoRef (datos.gob.ar, CC BY 4.0). Answers are
// kept for a day, so repeated searches do not use up the provider's quota. The client
// passed in sets the time limit.
public sealed class GeoRefPlaceClient(HttpClient client, TimeProvider clock) : IDisposable
{
    private static readonly TimeSpan Lifetime = TimeSpan.FromDays(1);
    private const int MaxEntries = 500;
    private readonly ConcurrentDictionary<string,
        (DateTimeOffset At, IReadOnlyList<GeoRefLocalityCandidate> Places)> cache = new();

    public async Task<IReadOnlyList<GeoRefLocalityCandidate>> SearchAsync(
        string query, CancellationToken cancellationToken)
    {
        var key = GeoRefLocalitySearch.Normalize(query);
        var now = clock.GetUtcNow();
        if (cache.TryGetValue(key, out var hit) && now - hit.At < Lifetime) return hit.Places;

        var json = await ProviderJsonTransport.GetAsync(client,
            new Uri(client.BaseAddress!, $"localidades?nombre={Uri.EscapeDataString(query)}&max=5"),
            cancellationToken);
        try
        {
            var places = GeoRefLocalityParser.Parse(json).Candidates;
            if (cache.Count >= MaxEntries) cache.Clear();
            cache[key] = (now, places);
            return places;
        }
        catch (JsonException exception)
        {
            throw new ProviderFetchException(ProviderFetchFailure.SchemaMismatch,
                "GeoRef response schema changed.", innerException: exception);
        }
    }

    public void Dispose() => client.Dispose();
}
