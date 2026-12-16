using System.Net;
using FluentAssertions;
using SubmittalTracker.Tests.Web.Fixtures;
using SubmittalTracker.Tests.Web.LinkIntegrity.Assertions;
using Xunit;

namespace SubmittalTracker.Tests.Web.LinkIntegrity.Integration;

/// <summary>
/// Same bug class as <see cref="AnchorHrefTests"/> but for form actions.
/// A <c>&lt;form asp-action="X"&gt;</c> without <c>asp-controller</c> produces
/// <c>action=""</c> when X isn't on the current controller — the form posts
/// to the current URL and silently fails.
/// </summary>
public sealed class FormActionTests : IClassFixture<WebTestFixture>
{
    private readonly SubmittalTrackerWebFactory _factory;

    public FormActionTests(WebTestFixture fixture) => _factory = fixture.Factory;

    [Theory]
    [InlineData("/CompaniesList")]
    [InlineData("/ProjectsList")]
    [InlineData("/UsersList")]
    [InlineData("/SubmittalsList")]
    public async Task ListPage_EveryFormHasNonEmptyAction(string url)
    {
        var client = await _factory.CreateSignedInClientAsync(
            WebTestData.AdminEmail, WebTestData.Password);

        var response = await client.GetAsync(url);
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var html = await response.Content.ReadAsStringAsync();
        var actions = await HtmlLinkExtractor.ExtractFormActionsAsync(html);

        actions.Where(string.IsNullOrEmpty).Should().BeEmpty(
            $"every form on '{url}' must have a resolved action URL");
    }
}