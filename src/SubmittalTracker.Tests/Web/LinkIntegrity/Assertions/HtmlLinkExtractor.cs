using AngleSharp.Html.Parser;

namespace SubmittalTracker.Tests.Web.LinkIntegrity.Assertions;

/// <summary>
/// Extracts anchor hrefs and form actions from rendered HTML. Empty strings
/// are returned as-is (not filtered out) so tests fail loudly when the tag
/// helper produced a null href — that's the entire bug class these tests
/// guard against.
/// </summary>
public static class HtmlLinkExtractor
{
    public static async Task<IReadOnlyList<string>> ExtractAnchorHrefsAsync(string html)
    {
        var parser = new HtmlParser();
        var doc = await parser.ParseDocumentAsync(html);

        return doc.QuerySelectorAll("a[href], a:not([href])")
            .Select(a => a.GetAttribute("href") ?? string.Empty)
            .ToList();
    }

    public static async Task<IReadOnlyList<string>> ExtractFormActionsAsync(string html)
    {
        var parser = new HtmlParser();
        var doc = await parser.ParseDocumentAsync(html);

        return doc.QuerySelectorAll("form")
            .Select(f => f.GetAttribute("action") ?? string.Empty)
            .ToList();
    }

    public static async Task<IReadOnlyList<string>> ExtractNavigationAnchorsAsync(string html)
    {
        var parser = new HtmlParser();
        var doc = await parser.ParseDocumentAsync(html);

        return doc.QuerySelectorAll(".navbar a")
            .Select(a => a.GetAttribute("href") ?? string.Empty)
            .ToList();
    }

    public static async Task<IReadOnlyList<string>> ExtractBreadcrumbAnchorsAsync(string html)
    {
        var parser = new HtmlParser();
        var doc = await parser.ParseDocumentAsync(html);

        return doc.QuerySelectorAll(".breadcrumb a, nav[aria-label='breadcrumb'] a")
            .Select(a => a.GetAttribute("href") ?? string.Empty)
            .ToList();
    }
}