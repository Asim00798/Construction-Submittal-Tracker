using System.Reflection;
using FluentAssertions;
using SubmittalTracker.Domain.Submittals.Entities;
using Xunit;

namespace SubmittalTracker.Tests.Architecture.Structural;

/// <summary>
/// Enforces AP-01 (framework-free Domain) and ADR-0001. The Domain assembly
/// must carry no reference to any Microsoft framework assembly — no EF Core,
/// no ASP.NET Core, no DI abstractions, no logging providers. This is the
/// structural guarantee that makes the Domain testable in isolation.
/// </summary>
public sealed class NoFrameworkInDomainTests
{
    private static readonly Assembly DomainAssembly = typeof(Submittal).Assembly;

    [Fact]
    public void Domain_ShouldNotReferenceAnyMicrosoftAssembly()
    {
        var microsoftReferences = DirectReferenceNames(DomainAssembly)
            .Where(name => name.StartsWith("Microsoft.", StringComparison.Ordinal))
            .ToArray();

        microsoftReferences.Should().BeEmpty(
            "Domain is framework-free (AP-01). References found: " +
            string.Join(", ", microsoftReferences));
    }

    [Fact]
    public void Domain_ShouldOnlyReferenceSystemAndSelf()
    {
        // System.* and System.Runtime are unavoidable — they carry primitives,
        // collections, LINQ. Anything else is a leak.
        var unexpectedReferences = DirectReferenceNames(DomainAssembly)
            .Where(name => !name.StartsWith("System", StringComparison.Ordinal))
            .Where(name => name != "SubmittalTracker.Domain")
            .ToArray();

        unexpectedReferences.Should().BeEmpty(
            "Domain may only reference System.* and itself. " +
            "Unexpected references: " + string.Join(", ", unexpectedReferences));
    }

    private static string[] DirectReferenceNames(Assembly assembly)
        => assembly.GetReferencedAssemblies()
            .Where(a => a.Name is not null)
            .Select(a => a.Name!)
            .ToArray();
}