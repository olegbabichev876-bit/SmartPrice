using System.Globalization;
using System.Text.Json;
using System.Text.RegularExpressions;
using HtmlAgilityPack;

namespace SmartPrice.VekParser.Parsing;

public sealed partial class VekPageParser(HttpClient http, ILogger<VekPageParser> logger)
{
    public async Task<ParseResult> ParseAsync(string url, CancellationToken ct = default)
    {
        try
        {
            var response = await http.GetAsync(url, ct);
            if (!response.IsSuccessStatusCode)
                return new ParseResult(0, false, $"HTTP {(int)response.StatusCode}");

            var html = await response.Content.ReadAsStringAsync(ct);

            var price = TryJsonLd(html) ?? TryItemprop(html) ?? TryRegex(html);
            if (price is null)
                return new ParseResult(0, false, "Price not found in page");

            logger.LogDebug("Parsed {Price} BYN from {Url}", price.Value, url);
            return new ParseResult(price.Value, true);
        }
        catch (Exception ex)
        {
            return new ParseResult(0, false, ex.Message);
        }
    }

    private static decimal? TryJsonLd(string html)
    {
        var doc = new HtmlDocument();
        doc.LoadHtml(html);
        var scripts = doc.DocumentNode.SelectNodes("//script[@type='application/ld+json']");
        if (scripts is null) return null;

        foreach (var script in scripts)
        {
            try
            {
                using var json = JsonDocument.Parse(script.InnerText);
                if (!json.RootElement.TryGetProperty("offers", out var offers)) continue;

                var target = offers.ValueKind == JsonValueKind.Array ? offers[0] : offers;
                if (!target.TryGetProperty("price", out var p)) continue;

                if (p.ValueKind == JsonValueKind.Number) return p.GetDecimal();
                if (decimal.TryParse(p.GetString(), NumberStyles.Any, CultureInfo.InvariantCulture, out var d)) return d;
            }
            catch { /* skip malformed JSON-LD */ }
        }

        return null;
    }

    private static decimal? TryItemprop(string html)
    {
        var doc = new HtmlDocument();
        doc.LoadHtml(html);
        var node = doc.DocumentNode.SelectSingleNode("//*[@itemprop='price']");
        if (node is null) return null;

        var raw = node.GetAttributeValue("content", null) ?? node.InnerText.Trim();
        return decimal.TryParse(raw, NumberStyles.Any, CultureInfo.InvariantCulture, out var d) ? d : null;
    }

    private static decimal? TryRegex(string html)
    {
        var m = PriceRegex().Match(html);
        if (!m.Success) return null;

        var raw = m.Groups[1].Value.Replace(" ", "").Replace(",", ".");
        return decimal.TryParse(raw, NumberStyles.Any, CultureInfo.InvariantCulture, out var d) ? d : null;
    }

    [GeneratedRegex(@"""price""\s*:\s*[""']?([\d\s,\.]+)[""']?", RegexOptions.IgnoreCase)]
    private static partial Regex PriceRegex();
}
