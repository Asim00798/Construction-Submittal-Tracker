using System.Reflection;
using FluentAssertions;
using SubmittalTracker.Domain.Submittals.Entities;
using Xunit;

namespace SubmittalTracker.Tests.Architecture.Structural;

/// <summary>
/// Enforces AP-01 (framework-free Domain) and ADR-0001. The Domain assembly
/// must carry no direct reference to any Microsoft framework assembly — no
/// EF Core, no ASP.NET Core, no DI abstractions, no logging providers. This
/// is the structural guarantee that makes the Domain testable in isolation.
/// </summary>
public sealed class NoFrameworkInDomainTests
{
    private const string DomainAssemblyName = "SubmittalTracker.Domain";
    private static readonly Assembly DomainAssembly = typeof(Submittal).Assembly;

    // ── Reference checks ────────────────────────────────────────────

    [Fact]
    public void Domain_ShouldNotReferenceAnyMicrosoftAssembly()
    {
        // Any assembly in the Microsoft.* namespace is a framework leak —
        // EF Core, ASP.NET Core, DI abstractions, logging providers, all live
        // there. If the Domain stops being framework-free, this is the first
        // test to catch it.
        AssertNoReferencesMatching(
            predicate: name => name.StartsWith("Microsoft.", StringComparison.Ordinal),
            reason: "Domain is framework-free (AP-01)");
    }

    [Fact]
    public void Domain_ShouldOnlyReferenceSystemAndSelf()
    {
        // System.* (BCL) and the Domain assembly itself are the only
        // references a framework-free Domain may carry. Anything else — a
        // third-party library, an unexpected project reference — is a leak.
        AssertNoReferencesMatching(
            predicate: name => !IsSystemAssembly(name) && name != DomainAssemblyName,
            reason: "Domain may only reference System.* and itself");
    }

    // ── Helpers ─────────────────────────────────────────────────────

    /// <summary>
    /// Asserts no direct assembly reference of <see cref="DomainAssembly"/>
    /// matches <paramref name="predicate"/>. On failure, lists the offending
    /// references plus the given <paramref name="reason"/> — so a reviewer
    /// can see *which* reference leaked, not just that one exists.
    /// </summary>
    private static void AssertNoReferencesMatching(Func<string, bool> predicate, string reason)
    {
        var offending = DirectReferenceNames(DomainAssembly)
            .Where(predicate)
            .ToArray();

        offending.Should().BeEmpty($"{reason}. References found: {string.Join(", ", offending)}");
    }

    /// <summary>
    /// Returns the names of assemblies that <paramref name="assembly"/>
    /// directly references. Transitive references are not included — a
    /// transitive Microsoft.* reference through a System.* assembly does not
    /// represent a direct framework dependency of the Domain.
    /// </summary>
    private static string[] DirectReferenceNames(Assembly assembly) =>
        assembly.GetReferencedAssemblies()
            .Where(a => a.Name is not null)
            .Select(a => a.Name!)
            .ToArray();

    /// <summary>
    /// True when <paramref name="name"/> is a BCL assembly — either the
    /// legacy `System` assembly itself (mscorlib in .NET Framework) or any
    /// assembly under the `System.` namespace prefix. The prefix is anchored
    /// with the trailing dot so an assembly like `SystemFoo` would *not* be
    /// mistaken for a System assembly — the original bare `StartsWith("System")`
    /// check would have allowed that false positive.
    /// </summary>
    private static bool IsSystemAssembly(string name) =>
        name == "System" || name.StartsWith("System.", StringComparison.Ordinal);
}