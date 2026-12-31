using System.Collections.Frozen;
using AlertaRio.Infrastructure.Live;

namespace AlertaRio.Api.Features;

public sealed record ForecastDto(
    DateTimeOffset? IssuedAt, IReadOnlyList<ForecastPoint> Points, string SourceUrl);

// Ports of the Paraná with an official INA forecast on the same gauge as the measurement,
// checked on 2026-12-31. The Paraguay run (312) is left out: its values do not match the
// charts INA publishes.
internal static class OfficialForecast
{
    private const string SourceUrl = "https://alerta.ina.gob.ar/a5/diario/reporte_diario";

    // Station identifier to forecast series.
    private static readonly FrozenDictionary<string, int> Series = new Dictionary<string, int>
    {
        ["ina-19"] = 1540, // Corrientes
        ["ina-20"] = 3523, // Barranqueras
        ["ina-23"] = 3524, // Goya
        ["ina-24"] = 3526, // Reconquista
        ["ina-26"] = 3527, // La Paz
        ["ina-29"] = 3408, // Paraná
        ["ina-30"] = 1542, // Santa Fe
        ["ina-34"] = 3412, // Rosario
    }.ToFrozenDictionary(StringComparer.Ordinal);

    public static bool Covers(string stationId) => Series.ContainsKey(stationId);

    public static ForecastDto Build(string stationId, ForecastRun run) =>
        run.Series.TryGetValue(Series[stationId], out var points) && points.Count > 0
            ? new(run.IssuedAt, points, SourceUrl)
            : new(null, [], SourceUrl);
}
