using System.Text.Json;
using System.Text.RegularExpressions;
using HtmlAgilityPack;

namespace SmartPrice.Api.Application.Services;

public sealed partial class ProductMatchingService(
    HttpClient http,
    ILogger<ProductMatchingService> logger)
{
    private const string OnlinerSearchApi =
        "https://catalog.onliner.by/sdapi/catalog.api/search/products?query={0}&limit=3";

    private const string VekSearchUrl =
        "https://www.21vek.by/search/?q={0}";

    // Returns the best-match catalog URL on Onliner for the given product title
    public async Task<string?> FindOnOnlinerAsync(string productTitle, CancellationToken ct = default)
    {
        try
        {
            var url = string.Format(OnlinerSearchApi, Uri.EscapeDataString(productTitle));
            var response = await http.GetAsync(url, ct);
            if (!response.IsSuccessStatusCode) return null;

            using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync(ct));
            if (!json.RootElement.TryGetProperty("products", out var products)) return null;
            if (products.GetArrayLength() == 0) return null;

            var first = products[0];

            // Prefer parent_key (canonical color-agnostic variant) over the specific
            // color variant returned by the search, so we always link to a stable URL.
            // Build URL from schema + manufacturer + parent_key when all three are present.
            if (first.TryGetProperty("parent_key", out var parentKey) &&
                first.TryGetProperty("schema", out var schema) &&
                first.TryGetProperty("manufacturer", out var mfr) &&
                schema.TryGetProperty("key", out var schemaKey) &&
                mfr.TryGetProperty("key", out var mfrKey))
            {
                var pk = parentKey.GetString();
                var sk = schemaKey.GetString();
                var mk = mfrKey.GetString();
                if (!string.IsNullOrEmpty(pk) && !string.IsNullOrEmpty(sk) && !string.IsNullOrEmpty(mk))
                    return $"https://catalog.onliner.by/{sk}/{mk}/{pk}";
            }

            // html_url is the catalog page; url is the internal API endpoint
            if (first.TryGetProperty("html_url", out var htmlUrl))
                return htmlUrl.GetString();
            if (first.TryGetProperty("url", out var urlProp))
                return urlProp.GetString();
        }
        catch (Exception ex)
        {
            logger.LogWarning("Onliner search failed for '{Title}': {Error}", productTitle, ex.Message);
        }

        return null;
    }

    // Returns the best-match product URL on 21vek for the given product title
    public async Task<string?> FindOn21vekAsync(string productTitle, CancellationToken ct = default)
    {
        try
        {
            var url = string.Format(VekSearchUrl, Uri.EscapeDataString(productTitle));
            var response = await http.GetAsync(url, ct);
            if (!response.IsSuccessStatusCode) return null;

            var html = await response.Content.ReadAsStringAsync(ct);

            // Try XPath first (structured search results)
            var doc = new HtmlDocument();
            doc.LoadHtml(html);
            var node = doc.DocumentNode.SelectSingleNode(
                "//a[contains(@href,'21vek.by/') and contains(@href,'.html')]");
            if (node is not null)
            {
                var href = node.GetAttributeValue("href", null);
                if (href is not null) return href;
            }

            // Fallback: regex for product links in HTML
            var m = VekProductLinkRegex().Match(html);
            if (m.Success) return m.Groups[1].Value;
        }
        catch (Exception ex)
        {
            logger.LogWarning("21vek search failed for '{Title}': {Error}", productTitle, ex.Message);
        }

        return null;
    }

    [GeneratedRegex(@"href=""(https://www\.21vek\.by/[a-z0-9_/]+_[a-z0-9_]+_\d+\.html)""",
        RegexOptions.IgnoreCase)]
    private static partial Regex VekProductLinkRegex();
}
