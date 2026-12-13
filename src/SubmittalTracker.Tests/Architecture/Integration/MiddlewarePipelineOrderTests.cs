using FluentAssertions;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.VisualStudio.TestPlatform.TestHost;
using Xunit;

namespace SubmittalTracker.Tests.Architecture.Integration;

/// <summary>
/// Verifies the middleware pipeline order by observing its EFFECTS, not its
/// internal registration. Ordering matters — CorrelationId must run before
/// GlobalException so error logs carry the correlation ID; the HTTP-to-HTTPS
/// redirect must run before static files so asset requests upgrade too.
/// <para>
/// <b>Requires</b> <c>public partial class Program { }</c> at the bottom of
/// <c>Program.cs</c> — the standard marker that lets <c>WebApplicationFactory</c>
/// resolve the Web assembly's entry point.
/// </para>
/// </summary>
public sealed class MiddlewarePipelineOrderTests
    : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly WebApplicationFactory<Program> _factory;

    public MiddlewarePipelineOrderTests(WebApplicationFactory<Program> factory) => _factory = factory;

    [Fact]
    public async Task CorrelationId_IsPresentOnEveryResponse_EvenWhenExceptionHandlingFires()
    {
        // If CorrelationId runs BEFORE GlobalException (correct order), the
        // error middleware can read the correlation ID and echo it back. If the
        // order were reversed, the error response would lack the header.
        var client = _factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false,
        });

        var response = await client.GetAsync("/home/status?code=403");

        response.Headers.Should().ContainKey("X-Correlation-Id");
    }

    [Fact]
    public async Task UnauthenticatedRequest_RedirectsToLogin_NotForbidden()
    {
        // Proves cookie authentication is configured with LoginPath, and that
        // Authentication middleware runs BEFORE Authorization.
        var client = _factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false,
        });

        var response = await client.GetAsync("/CompaniesList");

        response.StatusCode.Should().Be(System.Net.HttpStatusCode.Redirect);
        response.Headers.Location!.OriginalString.Should()
            .Contain("/account/login", "the authentication middleware must redirect anonymous requests");
    }

    [Fact]
    public async Task UnknownRoute_IsReExecutedToCustomErrorPage()
    {
        // Proves UseStatusCodePagesWithReExecute runs after UseRouting and
        // before UseEndpoints — the standard placement that catches 404s.
        var client = _factory.CreateClient();

        var response = await client.GetAsync("/this-route-does-not-exist");

        response.StatusCode.Should().Be(System.Net.HttpStatusCode.NotFound);
        var body = await response.Content.ReadAsStringAsync();
        body.Should().Contain("not found", "the custom error page should have rendered");
    }
}