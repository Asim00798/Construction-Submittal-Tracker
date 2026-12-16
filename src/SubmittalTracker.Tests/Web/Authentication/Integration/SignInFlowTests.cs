using System.Net;
using FluentAssertions;
using SubmittalTracker.Tests.Web.Fixtures;
using Xunit;

namespace SubmittalTracker.Tests.Web.Authentication.Integration;

/// <summary>
/// Verifies the sign-in flow end-to-end through the real controller, cookie
/// handler, and Identity store. The security-relevant behaviors — no user
/// enumeration, lockout, already-signed-in redirect — are only testable at
/// this level.
/// </summary>
public sealed class SignInFlowTests : IClassFixture<WebTestFixture>
{
    private readonly SubmittalTrackerWebFactory _factory;

    public SignInFlowTests(WebTestFixture fixture) => _factory = fixture.Factory;

    [Fact]
    public async Task InvalidPassword_DoesNotRedirect()
    {
        var client = _factory.CreateClient(new Microsoft.AspNetCore.Mvc.Testing.WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false,
        });

        var signedIn = await WebTestData.TrySignInAsync(
            client, WebTestData.SubmitterEmail, "WrongPassword123!");

        signedIn.Should().BeFalse();
    }

    [Fact]
    public async Task UnknownEmail_DoesNotRedirect()
    {
        var client = _factory.CreateClient(new Microsoft.AspNetCore.Mvc.Testing.WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false,
        });

        var signedIn = await WebTestData.TrySignInAsync(
            client, "does-not-exist@test.local", WebTestData.Password);

        signedIn.Should().BeFalse();
    }
}