using System.Globalization;
using System.Text.Json;

namespace AlertaRio.Infrastructure.Live;

// Daily Gualeguay river levels published by the Entre Ríos hydraulics office,
// read from the JSON its own chart page uses. Optional: any failure yields null.
public sealed class ProvincialLevelsClient(HttpClient client)
{
    private const string Page = "https://hidraulica.gob.ar/gualeguay_nivhidr.php";
    private const string Data = "https://hidraulica.gob.ar/gualeguay_nivhidr.ajax.php";

    public async Task<SecondarySource?> GetAsync(string station, CancellationToken cancellationToken)
    {
        try
        {
            var json = await client.GetStringAsync($"{Data}?estacion={station}&tiempo=B",
                cancellationToken);
            var readings = Parse(json);
            return readings.Count == 0 ? null
                : new SecondarySource("Dirección de Hidráulica de Entre Ríos", Page, readings);
        }
        catch (Exception exception) when (exception is HttpRequestException or JsonException or
            TaskCanceledException or KeyNotFoundException or InvalidOperationException or
            FormatException)
        {
            return null;
        }
    }

    // [{"f":"2026-12-30","v":"664"}], with the height in centimetres.
    internal static IReadOnlyList<SecondaryReading> Parse(string json)
    {
        using var document = JsonDocument.Parse(json);
        return document.RootElement.EnumerateArray()
            .Select(row => new SecondaryReading(
                DateOnly.ParseExact(row.GetProperty("f").GetString()!, "yyyy-MM-dd",
                    CultureInfo.InvariantCulture),
                decimal.Parse(row.GetProperty("v").GetString()!, CultureInfo.InvariantCulture) / 100))
            .OrderBy(reading => reading.Date)
            .ToArray();
    }
}
