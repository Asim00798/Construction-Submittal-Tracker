using System.Net;
using FluentAssertions;
using SubmittalTracker.Tests.Web.Fixtures;
using Xunit;

namespace SubmittalTracker.Tests.Web.Authorization.Integration;

/// <summary>
/// Verifies each workflow's role restriction is enforced. A wrong or missing
/// policy on a controller silently allows the wrong role through — the tests
/// below catch that per controller.
/// </summary>
public sealed class PolicyEnforcementTests : IClassFixture<WebTestFixture>
{
    private readonly SubmittalTrackerWebFactory _factory;

    public PolicyEnforcementTests(WebTestFixture fixture) => _factory = fixture.Factory;

    [Fact]
    public async Task Pm_CannotAccessSubmittalCreateRoute()
    {
        var client = await _factory.CreateSignedInClientAsync(
            WebTestData.PmEmail, WebTestData.Password);

        var response = await client.GetAsync("/SubmittalCreate/Create");

        response.StatusCode.Should().Be(HttpStatusCode.Redirect);
        response.Headers.Location!.OriginalString.Should().Contain("/home/status");
    }

    [Fact]
    public async Task Admin_CannotAccessPmOnlyCreateProject()
    {
        // Admin is read-only for projects per ADR-0005 — creation remains PM-only.
        var client = await _factory.CreateSignedInClientAsync(
            WebTestData.AdminEmail, WebTestData.Password);

        var response = await client.GetAsync("/ProjectsCreate/Create");

        response.StatusCode.Should().Be(HttpStatusCode.Redirect);
        response.Headers.Location!.OriginalString.Should().Contain("/home/status");
    }
}