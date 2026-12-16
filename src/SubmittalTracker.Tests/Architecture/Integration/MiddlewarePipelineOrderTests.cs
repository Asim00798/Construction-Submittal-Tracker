using FluentAssertions;
using Microsoft.AspNetCore.Mvc.Testing;
using Xunit;

namespace SubmittalTracker.Tests.Architecture.Integration;

public sealed class MiddlewarePipelineOrderTests
    : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly WebApplicationFactory<Program> _factory;

    public MiddlewarePipelineOrderTests(WebApplicationFactory<Program> factory) => _factory = factory;

    [Fact]
    public async Task CorrelationId_IsPresentOnEveryResponse_EvenWhenExceptionHandlingFires()
    {
        var client = _factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false,
        });

        var response = await client.GetAsync("/home/status?code=403");

        // FIX: matches the constant in CorrelationIdMiddleware
        // (private const string HeaderName = "X-Correlation-ID").
        // FluentAssertions ContainKey is case-sensitive.
        response.Headers.Should().ContainKey("X-Correlation-ID");
    }

    [Fact]
    public async Task UnauthenticatedRequest_RedirectsToLogin_NotForbidden()
    {
        var client = _factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false,
        });

        var response = await client.GetAsync("/CompaniesList");

        response.StatusCode.Should().Be(System.Net.HttpStatusCode.Redirect);
        response.Headers.Location!.OriginalString.Should()
            .Contain("/account/login");
    }

    [Fact]
    public async Task UnknownRoute_IsReExecutedToCustomErrorPage()
    {
        var client = _factory.CreateClient();

        var response = await client.GetAsync("/this-route-does-not-exist");

        response.StatusCode.Should().Be(System.Net.HttpStatusCode.NotFound);
        var body = await response.Content.ReadAsStringAsync();
        body.Should().Contain("not found");
    }
}