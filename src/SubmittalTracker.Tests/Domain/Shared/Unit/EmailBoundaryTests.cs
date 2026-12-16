using FluentAssertions;
using SubmittalTracker.Domain.Shared.Exceptions;
using SubmittalTracker.Domain.Shared.ValueObjects;
using Xunit;

namespace SubmittalTracker.Tests.Domain.Shared.Unit;

public sealed class EmailBoundaryTests
{
    // ── Valid inputs ────────────────────────────────────────────────

    [Theory]
    [InlineData("a@b.co")]
    [InlineData("user@test.com")]
    [InlineData("user.name@test.com")]
    [InlineData("user+tag@test.com")]
    [InlineData("user_name@test.com")]
    [InlineData("user-dash@test.com")]
    [InlineData("user@sub.test.com")]
    [InlineData("user@test.com.au")]
    [InlineData("123@456.com")]
    [InlineData("user@test-domain.com")]
    [InlineData("UPPER@TEST.COM")]
    [InlineData("  user@test.com  ")]
    [InlineData("\tuser@test.com\t")]
    public void Create_ValidInput_ReturnsEmail(string input)
    {
        var act = () => Email.Create(input);
        act.Should().NotThrow();
    }

    [Theory]
    [InlineData("not-an-email")]
    [InlineData("@missing-local.com")]
    [InlineData("missing-domain@")]
    [InlineData("two@@at.com")]
    public void Email_InvalidFormat_Throws(string invalid)
    {
        var act = () => Email.Create(invalid);

        act.Should().Throw<ValueObjectValidationException>();
    }
    // ── Missing value ───────────────────────────────────────────────

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("\t\n\r")]
    public void Create_MissingValue_Throws(string? input)
    {
        var act = () => Email.Create(input);
        act.Should().Throw<ValueObjectValidationException>().WithMessage("*required*");
    }

    // ── @ structure ─────────────────────────────────────────────────

    [Theory]
    [InlineData("no-at-sign")]
    [InlineData("@test.com")]
    [InlineData("user@")]
    [InlineData("user@@test.com")]
    [InlineData("user@test@test.com")]
    public void Create_BadAtStructure_Throws(string input)
    {
        var act = () => Email.Create(input);
        act.Should().Throw<ValueObjectValidationException>();
    }

    [Fact]
    public void Email_NormalizesToLowercaseAndTrims()
    {
        var email = Email.Create("  USER@Example.COM  ");

        email.Value.Should().Be("user@example.com");
    }
    // ── Internal whitespace ─────────────────────────────────────────

    [Theory]
    [InlineData("user name@test.com")]
    [InlineData("user\tname@test.com")]
    [InlineData("user@test name.com")]
    [InlineData("user@te\tst.com")]
    public void Create_InternalWhitespace_Throws(string input)
    {
        var act = () => Email.Create(input);
        act.Should().Throw<ValueObjectValidationException>().WithMessage("*whitespace*");
    }

    // ── Local-part dot rules ────────────────────────────────────────

    [Theory]
    [InlineData(".user@test.com")]
    [InlineData("user.@test.com")]
    [InlineData("user..name@test.com")]
    public void Create_MisplacedDotInLocalPart_Throws(string input)
    {
        var act = () => Email.Create(input);
        act.Should().Throw<ValueObjectValidationException>();
    }

    // ── Domain structure ────────────────────────────────────────────

    [Theory]
    [InlineData("user@test")]
    [InlineData("user@.test.com")]
    [InlineData("user@test.com.")]
    [InlineData("user@test..com")]
    [InlineData("user@-test.com")]
    [InlineData("user@test.com-")]
    public void Create_InvalidDomain_Throws(string input)
    {
        var act = () => Email.Create(input);
        act.Should().Throw<ValueObjectValidationException>();
    }

    // ── Local-part length (64 chars per RFC 5321 §4.5.3.1.1) ────────

    [Fact]
    public void Create_LocalPartAtMaxLength_IsAccepted()
    {
        var email = Email.Create($"{new string('a', 64)}@test.com");
        email.LocalPart.Should().HaveLength(64);
    }

    [Fact]
    public void Create_LocalPartOneCharOverMaxLength_Throws()
    {
        var act = () => Email.Create($"{new string('a', 65)}@test.com");
        act.Should().Throw<ValueObjectValidationException>().WithMessage("*local part*");
    }

    // ── Total length (254 chars per RFC 5321 §4.5.3.1.3) ────────────

    [Fact]
    public void Create_TotalLengthAtMax254_IsAccepted()
    {
        var local = new string('a', 50);
        var domain = new string('b', 199) + ".com";
        var input = $"{local}@{domain}";

        input.Length.Should().Be(254);
        var email = Email.Create(input);
        email.Value.Should().Be(input);
    }

    [Fact]
    public void Create_TotalLengthOneCharOverMax_Throws()
    {
        var local = new string('a', 50);
        var domain = new string('b', 200) + ".com";
        var input = $"{local}@{domain}";

        input.Length.Should().Be(255);
        var act = () => Email.Create(input);
        act.Should().Throw<ValueObjectValidationException>().WithMessage("*254*");
    }

    // ── Normalization ───────────────────────────────────────────────

    [Fact]
    public void Create_NormalizesToLowerCaseAndTrimmedValue()
    {
        var email = Email.Create("  USER@TEST.COM  ");
        email.Value.Should().Be("user@test.com");
    }

    [Fact]
    public void Create_ValueEqualityIsByNormalizedForm()
    {
        var a = Email.Create("user@test.com");
        var b = Email.Create("  USER@TEST.COM  ");
        a.Should().Be(b);
    }

    // ── Boundary: hyphen at domain boundaries ───────────────────────

    // FIX: the two "KnownLimitation" tests were factually wrong. The VO's
    // EnsureValidDomain checks `!domain.StartsWith(Hyphen)` and
    // `!domain.EndsWith(Hyphen)` — so `-test.com` and `test-.com` ARE rejected.
    // Replace the "accepted" assertions with a rejection theory.
    [Theory]
    [InlineData("user@-test.com")]     // whole domain starts with hyphen → rejected
    [InlineData("user@test.com-")]     // whole domain ends with hyphen → rejected
    public void Create_DomainStartingOrEndingWithHyphen_IsRejected(string input)
    {
        var act = () => Email.Create(input);
        act.Should().Throw<ValueObjectValidationException>(
            "the VO checks domain.StartsWith(\"-\") and domain.EndsWith(\"-\") on the whole domain");
    }

    [Fact]
    public void Create_DomainLabelEndingInHyphen_IsAccepted_KnownLimitation()
    {
        // "test-.com" — hyphen at a label boundary, not the whole-domain boundary.
        // The VO does not split the domain into labels, so this is accepted.
        var email = Email.Create("user@test-.com");
        email.Domain.Should().Be("test-.com");
    }
}