using System.Net;
using FluentAssertions;
using SubmittalTracker.Tests.Web.Fixtures;
using Xunit;

namespace SubmittalTracker.Tests.Web.Authentication.Integration;

/// <summary>
/// Regression tests for the cookie redirect bug. Before the
/// CookieAuthenticationOptions fix, anonymous requests to protected pages
/// returned 403 (from the overridden OnRedirectToLogin handler) instead of
/// redirecting to /account/login. The bug made expired sessions useless —
/// the user had no way to sign back in without manually navigating to
/// the login page.
/// </summary>
public sealed class AnonymousRedirectTests : IClassFixture<WebTestFixture>
{
    private readonly SubmittalTrackerWebFactory _factory;

    public AnonymousRedirectTests(WebTestFixture fixture) => _factory = fixture.Factory;

    [Theory]
    [InlineData("/Dashboard")]
    [InlineData("/CompaniesList")]
    [InlineData("/ProjectsList")]
    [InlineData("/UsersList")]
    [InlineData("/SubmittalsList")]
    public async Task Anonymous_VisitingProtectedPage_RedirectsToLogin(string url)
    {
        var client = _factory.CreateClient(new Microsoft.AspNetCore.Mvc.Testing.WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false,
        });

        var response = await client.GetAsync(url);

        response.StatusCode.Should().Be(HttpStatusCode.Redirect,
            $"'{url}' requires authentication — anonymous requests must redirect, not 403");
        response.Headers.Location!.OriginalString.Should()
            .Contain("/account/login", "the redirect target must be the login page so the user can sign in");
    }

    [Fact]
    public async Task Anonymous_VisitingHome_RedirectsToLogin()
    {
        var client = _factory.CreateClient(new Microsoft.AspNetCore.Mvc.Testing.WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false,
        });

        var response = await client.GetAsync("/");

        response.StatusCode.Should().Be(HttpStatusCode.Redirect);
        response.Headers.Location!.OriginalString.Should()
            .Contain("/account/login", "HomeController redirects anonymous users to login");
    }
}