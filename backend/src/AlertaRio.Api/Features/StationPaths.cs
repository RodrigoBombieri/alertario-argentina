using System.Collections.Frozen;
using System.Globalization;
using System.Text;

namespace AlertaRio.Api.Features;

// Public address and river of each station. The addresses of the stations known on
// 2026-12-31 are written out so that they never change, even if INA renames a place or
// adds another with the same name. A station missing here gets its identifier at the
// end of the address, which keeps it unique.
internal static class StationPaths
{
    private const string Parana = "Paraná";

    // Stretches that INA publishes as if they were separate rivers.
    private static readonly FrozenSet<string> ParanaReaches = new[]
    {
        "Paraná Inferior", "Paraná Medio y Alto", "Paraná Guazú",
        "Paraná de las Palmas", "Paraná Ibicuy"
    }.ToFrozenSet(StringComparer.Ordinal);

    public static readonly FrozenDictionary<string, string> Known = new Dictionary<int, string>
    {
        [8] = "iguazu/andresito",
        [9] = "parana/puerto-iguazu",
        [10] = "parana/libertad",
        [11] = "parana/el-dorado",
        [12] = "parana/libertador",
        [13] = "parana/santa-ana",
        [14] = "parana/posadas",
        [15] = "parana/ituzaingo",
        [16] = "parana/ita-ibate",
        [17] = "parana/itati",
        [18] = "parana/paso-de-la-patria",
        [19] = "parana/corrientes",
        [20] = "barranqueras/barranqueras",
        [21] = "parana/empedrado",
        [22] = "parana/bella-vista",
        [23] = "parana/goya",
        [24] = "san-javier/reconquista",
        [25] = "parana/esquina",
        [26] = "parana/la-paz",
        [27] = "parana/santa-elena",
        [28] = "parana/hernandarias",
        [29] = "parana/parana",
        [30] = "parana/santa-fe",
        [31] = "parana/diamante",
        [32] = "victoria/victoria",
        [33] = "parana/san-lorenzo-san-martin",
        [34] = "parana/rosario",
        [35] = "parana/villa-constitucion",
        [36] = "parana/san-nicolas",
        [37] = "parana/ramallo",
        [38] = "parana/san-pedro",
        [39] = "baradero/baradero",
        [40] = "parana/zarate",
        [41] = "parana/campana",
        [42] = "parana/escobar",
        [43] = "la-tinta/villa-paranacito",
        [44] = "canal-gafotre/canal-nuevo",
        [45] = "parana/ibicuy",
        [46] = "gualeguay/puerto-ruiz",
        [47] = "rio-de-la-plata/martin-garcia",
        [48] = "parana/guazucito",
        [49] = "lujan/tigre",
        [50] = "lujan/dique-lujan",
        [51] = "chana/chana-mini",
        [52] = "lujan/san-fernando",
        [53] = "rio-de-la-plata/san-isidro",
        [54] = "rio-de-la-plata/olivos",
        [55] = "paraguay/puerto-pilcomayo",
        [57] = "paraguay/puerto-formosa",
        [58] = "paraguay/bermejo",
        [59] = "paraguay/isla-del-cerrito",
        [60] = "uruguay/pepiri-mini",
        [61] = "uruguay/el-soberbio",
        [63] = "uruguay/alba-posse",
        [64] = "uruguay/panambi",
        [65] = "uruguay/san-javier",
        [66] = "uruguay/puerto-concepcion",
        [67] = "uruguay/garruchos",
        [68] = "uruguay/santo-tome",
        [69] = "uruguay/alvear",
        [70] = "uruguay/la-cruz",
        [71] = "uruguay/yapeyu",
        [72] = "uruguay/paso-de-los-libres",
        [73] = "uruguay/bompland",
        [74] = "uruguay/monte-caseros",
        [75] = "uruguay/mocoreta",
        [76] = "uruguay/federacion",
        [77] = "uruguay/salto-grande-arriba",
        [78] = "uruguay/salto-grande-abajo",
        [79] = "uruguay/concordia",
        [80] = "uruguay/colon",
        [81] = "uruguay/concepcion-del-uruguay",
        [82] = "uruguay/campichuelo",
        [84] = "uruguay/boca-gualeguaychu",
        [85] = "rio-de-la-plata/buenos-aires",
        [86] = "rio-de-la-plata/la-plata",
        [99] = "uruguay/gualeguaychu",
        [2203] = "gualeguay/rosario-del-tala",
        [2205] = "gualeguay/villaguay",
        [2853] = "gualeguay/paso-alonso",
        [5430] = "uruguay/federacion-embalse",
        [6647] = "gualeguay/paso-duarte",
    }.ToFrozenDictionary(item => $"ina-{item.Key}", item => "/rio/" + item.Value, StringComparer.Ordinal);

    /// <summary>River to filter by, and the stretch name when INA splits the river.</summary>
    public static (string River, string? Reach) River(string published) =>
        ParanaReaches.Contains(published) ? (Parana, published[(Parana.Length + 1)..]) : (published, null);

    public static string For(string stationId, string name, string river) =>
        Known.TryGetValue(stationId, out var path) ? path
            : $"/rio/{Slug(River(river).River)}/{Slug(DisplayName(name))}-{stationId["ina-".Length..]}";

    public static string DisplayName(string name) => name.Replace(" (sensor)", "");

    private static string Slug(string value)
    {
        var result = new StringBuilder();
        foreach (var character in value.Normalize(NormalizationForm.FormD))
        {
            if (CharUnicodeInfo.GetUnicodeCategory(character) == UnicodeCategory.NonSpacingMark) continue;
            if (char.IsAsciiLetterOrDigit(character)) result.Append(char.ToLowerInvariant(character));
            else if (result.Length > 0 && result[^1] != '-') result.Append('-');
        }
        return result.ToString().TrimEnd('-');
    }
}
