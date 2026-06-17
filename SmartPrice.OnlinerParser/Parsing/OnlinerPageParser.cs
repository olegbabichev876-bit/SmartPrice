using System.Globalization;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace SmartPrice.OnlinerParser.Parsing;

public sealed partial class OnlinerPageParser(HttpClient http, ILogger<OnlinerPageParser> logger)
{
    // Onliner positions API: returns the minimum offer price across all shops
    private const string PositionsApiTemplate =
        "https://catalog.onliner.by/sdapi/catalog.api/products/{0}/positions";

    public async Task<ParseResult> ParseAsync(string url, CancellationToken ct = default)
    {
        try
        {
            var slug = ExtractSlug(url);
            if (slug is null)
                return new ParseResult(0, false, $"Cannot extract product slug from URL: {url}");

            var price = await TryPositionsApiAsync(slug, ct)
                     ?? await TryPageJsonLdAsync(url, ct);

            if (price is null)
                return new ParseResult(0, false, "Price not found via API or JSON-LD");

            logger.LogDebug("Parsed {Price} BYN for slug {Slug}", price.Value, slug);
            return new ParseResult(price.Value, true);
        }
        catch (Exception ex)
        {
            return new ParseResult(0, false, ex.Message);
        }
    }

    private async Task<decimal?> TryPositionsApiAsync(string slug, CancellationToken ct)
    {
        try
        {
            var apiUrl = string.Format(PositionsApiTemplate, slug);
            var response = await http.GetAsync(apiUrl, ct);
            if (!response.IsSuccessStatusCode) return null;

            using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync(ct));
            var root = json.RootElement;

            // positions.primary[0].price_min.amount  OR  positions.primary[0].prices.price_min.amount
            if (!root.TryGetProperty("positions", out var positions)) return null;
            if (!positions.TryGetProperty("primary", out var primary)) return null;
            if (primary.GetArrayLength() == 0) return null;

            var first = primary[0];

            // Try price_min.amount
            if (first.TryGetProperty("price_min", out var priceMin) &&
                priceMin.TryGetProperty("amount", out var amount))
                return ParseDecimal(amount.GetString());

            // Try prices.price_min.amount (alternate schema)
            if (first.TryGetProperty("prices", out var prices) &&
                prices.TryGetProperty("price_min", out var pm) &&
                pm.TryGetProperty("amount", out var amt))
                return ParseDecimal(amt.GetString());

            return null;
        }
        catch { return null; }
    }

    private async Task<decimal?> TryPageJsonLdAsync(string url, CancellationToken ct)
    {
        try
        {
            var response = await http.GetAsync(url, ct);
            if (!response.IsSuccessStatusCode) return null;

            var html = await response.Content.ReadAsStringAsync(ct);
            foreach (Match m in JsonLdRegex().Matches(html))
            {
                try
                {
                    using var json = JsonDocument.Parse(m.Groups[1].Value);
                    var root = json.RootElement;
                    if (!root.TryGetProperty("offers", out var offers)) continue;

                    var target = offers.ValueKind == JsonValueKind.Array ? offers[0] : offers;

                    if (target.TryGetProperty("lowPrice", out var low))
                        return ParseDecimal(low.ValueKind == JsonValueKind.Number
                            ? low.GetDecimal().ToString(CultureInfo.InvariantCulture)
                            : low.GetString());

                    if (target.TryGetProperty("price", out var p))
                        return p.ValueKind == JsonValueKind.Number
                            ? p.GetDecimal()
                            : ParseDecimal(p.GetString());
                }
                catch { /* skip malformed */ }
            }

            return null;
        }
        catch { return null; }
    }

    private static decimal? ParseDecimal(string? raw)
    {
        if (raw is null) return null;
        return decimal.TryParse(raw.Replace(" ", ""), NumberStyles.Any, CultureInfo.InvariantCulture, out var d)
            ? d : null;
    }

    private static string? ExtractSlug(string url)
    {
        var uri = new Uri(url);
        var segment = uri.Segments
            .Select(s => s.Trim('/'))
            .LastOrDefault(s => !string.IsNullOrEmpty(s));
        return segment;
    }

    [GeneratedRegex(@"<script[^>]+type=[""']application/ld\+json[""'][^>]*>([\s\S]*?)</script>",
        RegexOptions.IgnoreCase)]
    private static partial Regex JsonLdRegex();
}
