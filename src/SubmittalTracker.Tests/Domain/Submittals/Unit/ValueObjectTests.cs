using FluentAssertions;
using SubmittalTracker.Domain.Shared.Exceptions;
using SubmittalTracker.Domain.Shared.ValueObjects;
using SubmittalTracker.Domain.SpecSections.ValueObjects;
using SubmittalTracker.Domain.Submittals.ValueObjects;
using Xunit;

namespace SubmittalTracker.Tests.Domain.Submittals.Unit;

public sealed class ValueObjectTests
{  
    [Theory]
    [InlineData("033000")]
    [InlineData("03-30-00")]
    [InlineData("03 30 0")]
    [InlineData("03 30 000")]
    public void SpecSectionCode_RejectsMalformedCode(string invalid)
    {
        var act = () => SpecSectionCode.Create(invalid);

        act.Should().Throw<ValueObjectValidationException>();
    }

    [Fact]
    public void SpecSectionCode_NormalizesWhitespace()
    {
        var code = SpecSectionCode.Create("03  30  00");

        code.Code.Should().Be("03 30 00");
    }

    [Fact]
    public void SubmittalNumber_RendersWithThreeDigitSequence()
    {
        var number = SubmittalNumber.Create(SpecSectionCode.Create("03 30 00"), 5);

        number.ToString().Should().Be("03 30 00-005");
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void SubmittalNumber_NonPositiveSequence_Throws(int invalid)
    {
        var act = () => SubmittalNumber.Create(SpecSectionCode.Create("03 30 00"), invalid);

        act.Should().Throw<ValueObjectValidationException>();
    }

    [Fact]
    public void FileReference_EmptyGuid_Throws()
    {
        var act = () => FileReference.Create(Guid.Empty);

        act.Should().Throw<ValueObjectValidationException>();
    }

    [Fact]
    public void FileReference_ValidGuid_Succeeds()
    {
        var id = Guid.NewGuid();

        var reference = FileReference.Create(id);

        reference.FileId.Should().Be(id);
    }
}