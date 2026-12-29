using FluentAssertions;
using Streetcode.BLL.DTO.Streetcode.TextContent;
using Streetcode.BLL.MediatR.Streetcode.RelatedTerm.Create;
using Xunit;

namespace Streetcode.XUnitTest.MediatR.Streetcode.RelatedTerm.Create;

public class CreateRelatedTermCommandValidatorTests
{
    private readonly CreateRelatedTermCommandValidator _validator = new();

    [Theory]
    [InlineData(1, 1, true)]
    [InlineData(50, 1, true)]
    [InlineData(0, 1, false)]
    [InlineData(51, 1, false)]
    [InlineData(1, 0, false)]
    public void Validate_ChecksWordLengthAndTermId(int wordLength, int termId, bool isValid)
    {
        var dto = new RelatedTermDTO { Word = new string('a', wordLength), TermId = termId };

        var result = _validator.Validate(new CreateRelatedTermCommand(dto));

        result.IsValid.Should().Be(isValid);
    }

    [Fact]
    public void Validate_RelatedTermIsNull_ReturnsError()
    {
        var result = _validator.Validate(new CreateRelatedTermCommand(null!));

        result.IsValid.Should().BeFalse();
    }
}
