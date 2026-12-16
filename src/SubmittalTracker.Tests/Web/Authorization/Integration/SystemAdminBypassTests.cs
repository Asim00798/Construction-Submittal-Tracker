using System.Net;
using FluentAssertions;
using SubmittalTracker.Tests.Web.Fixtures;
using Xunit;

namespace SubmittalTracker.Tests.Web.Authorization.Integration;

/// <summary>
/// Verifies ADR-0005 — the System Administrator bypasses project membership for
/// read access. The Admin is not a project member (never added) but must see
/// any project's details for support and audit purposes.
/// </summary>
public sealed class SystemAdminBypassTests : IClassFixture<WebTestFixture>
{
    private readonly SubmittalTrackerWebFactory _factory;
    private readonly SeededWorld _world;

    public SystemAdminBypassTests(WebTestFixture fixture)
    {
        _factory = fixture.Factory;
        _world = fixture.World;
    }

    [Fact]
    public async Task Admin_CanReadAnyProjectDetails_EvenWithoutMembership()
    {
        var client = await _factory.CreateSignedInClientAsync(
            WebTestData.AdminEmail, WebTestData.Password);

        var response = await client.GetAsync($"/ProjectsDetails/Details/{_world.ProjectId}");

        response.StatusCode.Should().Be(HttpStatusCode.OK,
            "System Administrator must bypass project membership for read access (ADR-0005)");
    }

    [Fact]
    public async Task Admin_CanReadAnySubmittalDetails_EvenWithoutMembership()
    {
        var client = await _factory.CreateSignedInClientAsync(
            WebTestData.AdminEmail, WebTestData.Password);

        var response = await client.GetAsync($"/SubmittalsList");
        response.StatusCode.Should().Be(HttpStatusCode.OK,
            "the Admin sees the submittals list across all projects");
    }
}