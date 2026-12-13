using FluentAssertions;
using NetArchTest.Rules;
using SubmittalTracker.Application.Submittals.Internal;
using SubmittalTracker.Application.Submittals.Services;
using Xunit;

namespace SubmittalTracker.Tests.Architecture.Structural;

/// <summary>
/// Enforces Module Design §2.3 — types in a module's <c>.Internal</c>
/// sub-namespace are module-private. No other module may reference them
/// directly; cross-module collaboration goes through public contracts only.
/// </summary>
public sealed class ModuleBoundaryTests
{
    private static readonly System.Reflection.Assembly ApplicationAssembly =
        typeof(SubmittalsService).Assembly;

    [Fact]
    public void SubmittalsInternal_ShouldBeReferencedOnlyBySubmittalsModule()
    {
        var internalNamespace = typeof(SubmittalNumberGenerator).Namespace!;

        var result = Types.InAssembly(ApplicationAssembly)
            .That()
            .DoNotResideInNamespaceStartingWith("SubmittalTracker.Application.Submittals")
            .Should()
            .NotHaveDependencyOn(internalNamespace)
            .GetResult();

        result.IsSuccessful.Should().BeTrue(
            "Submittals.Internal is module-private. Failing types: " +
            string.Join(", ", result.FailingTypeNames ?? Array.Empty<string>()));
    }

    [Fact]
    public void SubmittalsServices_MayReferenceSubmittalsInternal()
    {
        // Sanity check: the module's own public surface is allowed to use its
        // own internal helpers (e.g., SubmittalsService depends on
        // SubmittalNumberGenerator). If this test fails, the internal-namespace
        // check above is meaningless — it would be vacuously true.
        var internalNamespace = typeof(SubmittalNumberGenerator).Namespace!;

        var result = Types.InAssembly(ApplicationAssembly)
            .That()
            .ResideInNamespaceStartingWith("SubmittalTracker.Application.Submittals")
            .And()
            .DoNotResideInNamespaceStartingWith(internalNamespace)
            .Should()
            .HaveDependencyOn(internalNamespace)
            .GetResult();

        result.IsSuccessful.Should().BeTrue(
            "Submittals module should use its own Internal helpers. " +
            "If this fails, the internal-namespace isolation test is vacuous.");
    }
}