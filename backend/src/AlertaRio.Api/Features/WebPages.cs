using System.Globalization;
using System.Net;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Text.Unicode;
using AlertaRio.Infrastructure.Live;
using AlertaRio.Infrastructure.Providers;

namespace AlertaRio.Api.Features;

// Serves the web app's page for each address with its own title, description and a
// readable version of the content, for search engines, link previews and browsers
// without JavaScript. The app replaces that content when it starts.
internal static partial class WebPages
{
    private const string Site = "AlertaRío";
    private const string Disclaimer = "Datos sin validar. No es un aviso oficial.";
    private static readonly CultureInfo Spanish = CultureInfo.GetCultureInfo("es-AR");
    private static readonly TimeSpan Argentina = TimeSpan.FromHours(-3);

    // Escapes what HTML needs and leaves accented letters readable.
    private static readonly HtmlEncoder Html = HtmlEncoder.Create(UnicodeRanges.All);

    private sealed record Page(string Title, string Description, string Path, string Body,
        object? Data = null, int Status = 200);

    public static void MapWebPages(this WebApplication app, string root)
    {
        var template = File.ReadAllText(Path.Combine(root, "index.html"));
        var baseUrl = (app.Configuration["Web:BaseUrl"] ?? "https://alertario.com.ar").TrimEnd('/');

        IResult Render(HttpContext context, Page page)
        {
            // A CDN may keep the page for a few minutes; browsers always ask again.
            if (page.Status == 200)
                context.Response.Headers.CacheControl =
                    "public, max-age=0, s-maxage=300";
            return Results.Content(Fill(template, baseUrl, page), "text/html; charset=utf-8",
                Encoding.UTF8, page.Status);
        }

        void Get(string route, Delegate handler) => app.MapGet(route, handler).ExcludeFromDescription();

        Get("/", async (HttpContext context, IServiceProvider services, TimeProvider clock) =>
        {
            var overview = await Overview(services, clock, context.RequestAborted);
            var body = new StringBuilder("<h1>Altura de los ríos hoy</h1><p>").Append(Disclaimer).Append("</p>");
            if (overview is null) body.Append("<p>Alturas: No disponible.</p>");
            else
            {
                body.Append("<ul>");
                foreach (var station in overview.Stations.OrderBy(item => item.River).ThenBy(item => item.Name))
                    body.Append($"<li><a href=\"{Text(station.Path)}\">{Text(station.Name)}</a>, río {Text(station.River)}: ")
                        .Append($"{Meters(station.Value)}, medido el {Moment(station.ObservedAt)}. Fuente: {Text(station.Source)}.</li>");
                body.Append("</ul>");
            }
            body.Append(Links());
            return Render(context, new Page($"Altura de los ríos hoy | {Site}",
                "Alturas de los ríos argentinos: estaciones en evacuación, en alerta y normales, y crecidas de la semana. No es un aviso oficial.",
                "/", body.ToString()));
        });

        Get("/mapa", (HttpContext context) => Render(context, new Page($"Mapa de estaciones | {Site}",
            "Mapa de las estaciones hidrométricas con su altura, tendencia y estado.", "/mapa",
            "<h1>Mapa de estaciones</h1><p>El mapa necesita JavaScript. <a href=\"/\">Ver la lista de estaciones</a></p>" + Links())));

        Get("/panorama", (HttpContext context) => Render(context, new Page($"Panorama de los ríos | {Site}",
            "Qué cambió en las últimas 24 horas y cómo está cada río, de aguas arriba a aguas abajo.", "/panorama",
            "<h1>Panorama de los ríos</h1><p>Necesita JavaScript. <a href=\"/\">Ver la lista de estaciones</a></p>" + Links())));

        Get("/favoritos", (HttpContext context) => Render(context, new Page($"Favoritos | {Site}",
            "Tus estaciones guardadas en este navegador.", "/favoritos",
            "<h1>Tus estaciones favoritas</h1><p>Los favoritos se guardan en el navegador y necesitan JavaScript.</p>" + Links())));

        foreach (var (slug, title, description) in new[]
                 {
                     ("como-leer-los-datos", "Cómo leer los datos", "Qué significan la altura, los niveles de alerta y evacuación y la tendencia."),
                     ("fuentes", "Fuentes", "De dónde vienen las alturas, la lluvia, las localidades y el mapa."),
                     ("privacidad", "Privacidad", "Qué información usa la web y qué no.")
                 })
            Get("/" + slug, (HttpContext context) =>
            {
                var file = Path.Combine(root, "info", slug + ".html");
                var content = File.Exists(file) ? File.ReadAllText(file) : "<p>No disponible.</p>";
                return Render(context, new Page($"{title} | {Site}", description, "/" + slug,
                    $"<h1>{title}</h1>{content}{Links()}"));
            });

        Get("/rio/{river}/{station}", async (string river, string station, HttpContext context,
            IServiceProvider services, TimeProvider clock) =>
        {
            var path = $"/rio/{river}/{station}";
            var overview = await Overview(services, clock, context.RequestAborted);
            var found = overview?.Stations.FirstOrDefault(item => item.Path == path);
            if (found is not null) return Render(context, StationPage(found));
            // Without the source it cannot be told whether a listed station has data.
            if (overview is null && StationPaths.Known.Values.Contains(path))
                return Render(context, new Page($"Estación no disponible | {Site}",
                    "Las alturas no están disponibles en este momento.", path,
                    "<h1>Estación no disponible</h1><p>Las alturas no están disponibles en este momento.</p>" + Links(), Status: 503));
            return Render(context, new Page($"Estación no encontrada | {Site}",
                "No existe una estación en esta dirección.", path,
                "<h1>Estación no encontrada</h1>" + Links(), Status: 404));
        });

        Get("/sitemap.xml", async (HttpContext context, IServiceProvider services, TimeProvider clock) =>
        {
            var overview = await Overview(services, clock, context.RequestAborted);
            var paths = new[] { "/", "/panorama", "/mapa", "/como-leer-los-datos", "/fuentes", "/privacidad" }
                .Concat((overview?.Stations.Select(item => item.Path) ?? StationPaths.Known.Values)
                    .Order(StringComparer.Ordinal));
            var xml = "<?xml version=\"1.0\" encoding=\"UTF-8\"?>\n<urlset xmlns=\"http://www.sitemaps.org/schemas/sitemap/0.9\">\n" +
                string.Concat(paths.Select(path => $"<url><loc>{Text(baseUrl + path)}</loc></url>\n")) + "</urlset>\n";
            return Results.Content(xml, "application/xml; charset=utf-8");
        });

        Get("/robots.txt", () => Results.Text($"User-agent: *\nAllow: /\nSitemap: {baseUrl}/sitemap.xml\n"));
    }

    // Null when there is no live source or it does not answer.
    private static async Task<OverviewDto?> Overview(
        IServiceProvider services, TimeProvider clock, CancellationToken token)
    {
        var source = services.GetService<InaLiveSource>();
        if (source is null) return null;
        try
        {
            return LiveOverview.Build(await source.GetAsync(token), clock.GetUtcNow());
        }
        catch (ProviderFetchException)
        {
            return null;
        }
    }

    private static Page StationPage(OverviewStationDto station)
    {
        var name = StationPaths.DisplayName(station.Name);
        var trend = Trend(station);
        var levels = $"Nivel de alerta: {Level(station.AlertLevel)}. Nivel de evacuación: {Level(station.EvacuationLevel)}.";
        var body =
            $"<h1>{Text(station.Name)}</h1><p>Río {Text(station.River)}{(station.Reach is null ? "" : ", tramo " + Text(station.Reach))} · {Text(station.Province)}</p>" +
            $"<p>Altura: {Meters(station.Value)}</p><p>{trend}</p><p>{StateText(station.State)}</p>" +
            $"<p>Medido el {Moment(station.ObservedAt)} (hora argentina). Fuente: {Text(station.Source)}.</p>" +
            $"<p>{levels}</p><p>{Disclaimer}</p>" + Links();
        var title = $"Altura {OfRiver(station.River)} en {name} hoy | {Site}";
        var description = $"{name}: {Meters(station.Value)}, medido el {Moment(station.ObservedAt)} (hora argentina). {trend.TrimStart('▲', '▼', '●', ' ')}. {Disclaimer}";
        var data = new Dictionary<string, object>
        {
            ["@context"] = "https://schema.org",
            ["@type"] = "Place",
            ["name"] = $"{name}, río {station.River}",
            ["description"] = description,
            ["geo"] = new Dictionary<string, object>
            {
                ["@type"] = "GeoCoordinates",
                ["latitude"] = station.Latitude,
                ["longitude"] = station.Longitude
            }
        };
        return new Page(title, description, station.Path, body, data);
    }

    private static string OfRiver(string river) =>
        river.StartsWith("Río ", StringComparison.Ordinal) || river.StartsWith("Canal ", StringComparison.Ordinal)
            ? $"del {river}" : $"del río {river}";

    // Same rule as the web app: stable only under 3 cm in 24 hours.
    private static string Trend(OverviewStationDto station)
    {
        const int stableCentimetresPerDay = 3;
        decimal change, daily;
        var hours = 24;
        if (station.Change24h is { } day) change = daily = Math.Round(day * 100);
        else if (station.Rate is { } rate)
        {
            hours = rate.Hours;
            change = Math.Round(rate.CmPerHour * hours);
            daily = rate.CmPerHour * 24;
        }
        else return "Tendencia no disponible";
        if (Math.Abs(daily) < stableCentimetresPerDay)
            return $"● Estable ({(change > 0 ? "+" : "")}{change:0} cm en {hours} h)";
        return $"{(daily > 0 ? "▲ Sube" : "▼ Baja")} {Math.Abs(change):0} cm en {hours} h";
    }

    private static string StateText(string state) => state switch
    {
        "evacuation" => "Sobre el nivel de evacuación",
        "alert" => "Sobre el nivel de alerta",
        "normal" => "Normal",
        "low" => "Aguas bajas",
        "outdated" => "Sin datos recientes",
        _ => "Sin nivel de alerta publicado"
    };

    private static string Meters(decimal value) => value.ToString("N2", Spanish) + " m";
    private static string Level(decimal? value) => value is null ? "No disponible" : Meters(value.Value);
    private static string Moment(DateTimeOffset value) =>
        value.ToOffset(Argentina).ToString("dd'/'MM 'a las' HH':'mm", CultureInfo.InvariantCulture);
    private static string Text(string value) => Html.Encode(value);

    private static string Links() =>
        "<nav><a href=\"/\">Todas las estaciones</a> · <a href=\"/como-leer-los-datos\">Cómo leer los datos</a> · " +
        "<a href=\"/fuentes\">Fuentes</a> · <a href=\"/privacidad\">Privacidad</a></nav>";

    private static string Fill(string template, string baseUrl, Page page)
    {
        var url = Text(baseUrl + page.Path);
        var title = Text(page.Title);
        var description = Text(page.Description);
        var head = new StringBuilder($"<title>{title}</title>\n")
            .Append($"<meta name=\"description\" content=\"{description}\">\n");
        if (page.Status == 200)
        {
            head.Append($"<link rel=\"canonical\" href=\"{url}\">\n")
                .Append("<meta property=\"og:type\" content=\"website\">\n")
                .Append($"<meta property=\"og:site_name\" content=\"{Site}\">\n")
                .Append("<meta property=\"og:locale\" content=\"es_AR\">\n")
                .Append($"<meta property=\"og:title\" content=\"{title}\">\n")
                .Append($"<meta property=\"og:description\" content=\"{description}\">\n")
                .Append($"<meta property=\"og:url\" content=\"{url}\">\n")
                .Append($"<meta property=\"og:image\" content=\"{Text(baseUrl)}/og.png\">\n")
                .Append("<meta property=\"og:image:width\" content=\"1200\">\n")
                .Append("<meta property=\"og:image:height\" content=\"630\">\n")
                .Append("<meta name=\"twitter:card\" content=\"summary_large_image\">\n");
            var data = page.Data ?? new Dictionary<string, object>
            {
                ["@context"] = "https://schema.org",
                ["@type"] = "WebPage",
                ["name"] = page.Title,
                ["description"] = page.Description,
                ["url"] = baseUrl + page.Path,
                ["inLanguage"] = "es-AR"
            };
            // The default encoder also escapes < and >, so the script cannot be closed early.
            head.Append($"<script type=\"application/ld+json\">{JsonSerializer.Serialize(data)}</script>\n");
        }
        else head.Append("<meta name=\"robots\" content=\"noindex\">\n");

        var html = DescriptionTag().Replace(template, "");
        html = TitleTag().Replace(html, _ => head.ToString(), 1);
        return html.Replace("<div id=\"app\"></div>",
            $"<div id=\"app\"><main class=\"prerender\">{page.Body}</main></div>", StringComparison.Ordinal);
    }

    [GeneratedRegex("<title>.*?</title>", RegexOptions.Singleline)]
    private static partial Regex TitleTag();

    [GeneratedRegex("<meta name=\"description\"[^>]*>")]
    private static partial Regex DescriptionTag();
}
