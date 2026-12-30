using FluentAssertions;
using Streetcode.BLL.DTO.Streetcode.TextContent.Fact;
using Streetcode.BLL.Enums;
using Streetcode.BLL.MediatR.Streetcode.Fact;
using Xunit;

namespace Streetcode.XUnitTest.MediatR.Streetcode.Fact;

public class FactUpdateCreateDtoValidatorTests
{
    private readonly FactUpdateCreateDtoValidator _validator = new();

    [Theory]
    [InlineData(1, true)]
    [InlineData(68, true)]
    [InlineData(0, false)]
    [InlineData(69, false)]
    public void Validate_ChecksTitleLength(int length, bool isValid)
    {
        var fact = CreateValidFact();
        fact.Title = new string('a', length);

        ShouldReportOnly(fact, nameof(fact.Title), isValid);
    }

    [Theory]
    [InlineData(1, true)]
    [InlineData(600, true)]
    [InlineData(0, false)]
    [InlineData(601, false)]
    public void Validate_ChecksFactContentLength(int length, bool isValid)
    {
        var fact = CreateValidFact();
        fact.FactContent = new string('a', length);

        ShouldReportOnly(fact, nameof(fact.FactContent), isValid);
    }

    [Theory]
    [InlineData(1, true)]
    [InlineData(0, false)]
    [InlineData(null, false)]
    public void Validate_ChecksImageId(int? imageId, bool isValid)
    {
        var fact = CreateValidFact();
        fact.ImageId = imageId;

        ShouldReportOnly(fact, nameof(fact.ImageId), isValid);
    }

    [Theory]
    [InlineData(null, true)]
    [InlineData(0, true)]
    [InlineData(200, true)]
    [InlineData(201, false)]
    public void Validate_ChecksImageDescriptionLength(int? length, bool isValid)
    {
        var fact = CreateValidFact();
        fact.ImageDescription = length is null ? null : new string('a', length.Value);

        ShouldReportOnly(fact, nameof(fact.ImageDescription), isValid);
    }

    [Theory]
    [InlineData(ModelState.Created, false)]
    [InlineData(ModelState.Updated, false)]
    [InlineData(ModelState.Deleted, true)]
    public void Validate_EmptyFact_IsValidOnlyWhenDeleted(ModelState modelState, bool isValid)
    {
        var fact = new FactUpdateCreateDto { ModelState = modelState };

        var result = _validator.Validate(fact);

        result.IsValid.Should().Be(isValid);
    }

    private static FactUpdateCreateDto CreateValidFact()
    {
        return new FactUpdateCreateDto
        {
            ModelState = ModelState.Created,
            Title = "Title",
            FactContent = "Content",
            ImageId = 10,
        };
    }

    private void ShouldReportOnly(FactUpdateCreateDto fact, string propertyName, bool isValid)
    {
        var invalidFields = _validator.Validate(fact).Errors.Select(error => error.PropertyName);

        invalidFields.Should().Equal(isValid ? Array.Empty<string>() : new[] { propertyName });
    }
}
