using FluentAssertions;
using NetArchTest.Rules;
using SubmittalTracker.Application.Submittals.Internal;
using SubmittalTracker.Application.Submittals.Services;
using Xunit;

namespace SubmittalTracker.Tests.Architecture.Structural;

public sealed class ModuleBoundaryTests
{
    private static readonly System.Reflection.Assembly ApplicationAssembly =
        typeof(SubmittalsService).Assembly;

    [Fact]
    public void SubmittalsInternal_ShouldBeReferencedOnlyBySubmittalsModuleOrDI()
    {
        var internalNamespace = typeof(SubmittalNumberGenerator).Namespace!;

        // FIX: exclude the DI composition root from the rule. Registering a
        // concrete implementation (AddScoped<SubmittalNumberGenerator>()) is
        // an unavoidable reference — the composition root is allowed to know
        // every type it wires up.
        var result = Types.InAssembly(ApplicationAssembly)
            .That()
            .DoNotResideInNamespaceStartingWith("SubmittalTracker.Application.Submittals")
            .And()
            .DoNotResideInNamespaceStartingWith("SubmittalTracker.Application.DependencyInjection")
            .Should()
            .NotHaveDependencyOn(internalNamespace)
            .GetResult();

        result.IsSuccessful.Should().BeTrue(
            "Submittals.Internal is module-private. Failing types: " +
            string.Join(", ", result.FailingTypeNames ?? Array.Empty<string>()));
    }

    [Fact]
    public void SubmittalsService_DependsOnSubmittalNumberGenerator()
    {
        // FIX: replaced the NetArchTest counterpart. NetArchTest's
        // HaveDependencyOn does not reliably detect constructor-parameter-only
        // dependencies (no direct method/field reference in IL beyond the ctor).
        // Reflection on the constructor is reliable and unambiguous.
        var paramTypes = typeof(SubmittalsService)
            .GetConstructors()
            .Single()
            .GetParameters()
            .Select(p => p.ParameterType);

        paramTypes.Should().Contain(typeof(SubmittalNumberGenerator),
            "sanity check: if this fails, the isolation rule above is vacuous — no type " +
            "would ever reference Internal and the rule would pass regardless");
    }
}