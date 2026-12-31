using System.Collections.Frozen;

namespace AlertaRio.Api.Features;

// INA station identifiers that take part in the weekly ranking: river gauges with a
// height series in the INA catalogue, checked on 2026-12-31. A new station is not
// ranked until it is added here.
//
// Left out on purpose:
//   5430 Federación Embalse and 77 Salto Grande Arriba: reservoir levels, moved by
//        the dam operation rather than by a flood.
//     76 Federación: its readings (about 32 m) do not match its published flood
//        levels (3.9 m and 4.2 m), so the scale is not confirmed.
internal static class RankedStations
{
    public static readonly FrozenSet<string> Ids = new[]
        {
            8, 9, 10, 11, 12, 13, 14, 15, 16, 17,
            18, 19, 20, 21, 22, 23, 24, 25, 26, 27,
            28, 29, 30, 31, 32, 33, 34, 35, 36, 37,
            38, 39, 40, 41, 42, 43, 44, 45, 46, 47,
            48, 49, 50, 51, 52, 53, 54, 55, 57, 58,
            59, 60, 61, 63, 64, 65, 66, 67, 68, 69,
            70, 71, 72, 73, 74, 75, 78, 79, 80, 81,
            82, 84, 85, 86, 99, 2203, 2205, 2853, 6647,
        }
        .Select(id => $"ina-{id}").ToFrozenSet(StringComparer.Ordinal);
}
