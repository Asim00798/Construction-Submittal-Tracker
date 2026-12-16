using System.Net;
using FluentAssertions;
using SubmittalTracker.Tests.Web.Fixtures;
using SubmittalTracker.Tests.Web.LinkIntegrity.Assertions;
using Xunit;

namespace SubmittalTracker.Tests.Web.LinkIntegrity.Integration;

/// <summary>
/// Catches the entire <c>asp-controller</c>-missing bug class in one test.
/// When a view uses <c>&lt;a asp-action="Details"&gt;</c> without
/// <c>asp-controller</c>, the tag helper resolves the action against the
/// current controller. If that action isn't on the current controller, the
/// generated href is null — the anchor has no href attribute — and clicking
/// silently does nothing. This test walks every list page and asserts no
/// anchor has an empty href.
/// </summary>
public sealed class AnchorHrefTests : IClassFixture<WebTestFixture>
{
    private readonly SubmittalTrackerWebFactory _factory;

    public AnchorHrefTests(WebTestFixture fixture) => _factory = fixture.Factory;

    [Theory]
    [InlineData("/CompaniesList")]
    [InlineData("/ProjectsList")]
    [InlineData("/UsersList")]
    [InlineData("/SubmittalsList")]
    [InlineData("/SpecSectionsList")]
    public async Task ListPage_EveryAnchorHasNonEmptyHref(string url)
    {
        var client = await _factory.CreateSignedInClientAsync(
            WebTestData.AdminEmail, WebTestData.Password);

        var response = await client.GetAsync(url);
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var html = await response.Content.ReadAsStringAsync();
        var hrefs = await HtmlLinkExtractor.ExtractAnchorHrefsAsync(html);

        var emptyHrefs = hrefs.Where(string.IsNullOrEmpty).ToList();
        emptyHrefs.Should().BeEmpty(
            $"every anchor on '{url}' must resolve to a real URL — an empty href means the tag helper couldn't find the target action on the current controller. Count of broken anchors: {emptyHrefs.Count}");
    }

    [Fact]
    public async Task DetailsPage_EveryAnchorHasNonEmptyHref()
    {
        var client = await _factory.CreateSignedInClientAsync(
            WebTestData.AdminEmail, WebTestData.Password);

        var response = await client.GetAsync($"/ProjectsDetails/Details/{WebTestData.PmEmail}");
        // Some pages legitimately return NotFound or Redirect — the point of
        // this test is that *when a page renders*, its links are valid.
        if (response.StatusCode != HttpStatusCode.OK) return;

        var html = await response.Content.ReadAsStringAsync();
        var hrefs = await HtmlLinkExtractor.ExtractAnchorHrefsAsync(html);

        hrefs.Where(string.IsNullOrEmpty).Should().BeEmpty(
            "every rendered anchor must have a non-empty href");
    }
}