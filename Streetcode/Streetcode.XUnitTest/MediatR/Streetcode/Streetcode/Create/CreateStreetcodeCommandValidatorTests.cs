using FluentAssertions;
using Streetcode.BLL.DTO.Streetcode;
using Streetcode.BLL.DTO.Streetcode.TextContent.Fact;
using Streetcode.BLL.MediatR.Streetcode.Streetcode.Create;
using Xunit;

namespace Streetcode.XUnitTest.MediatR.Streetcode.Streetcode.Create;

public class CreateStreetcodeCommandValidatorTests
{
    private readonly CreateStreetcodeCommandValidator _validator = new();

    [Fact]
    public void Validate_FormWithoutFacts_IsValid()
    {
        StreetcodeAdminFormDTO form = StreetcodeTestData.Form();

        var result = _validator.Validate(new CreateStreetcodeCommand(form));

        result.IsValid.Should().BeTrue();
    }

    [Fact]
    public void Validate_OneOfFactsIsInvalid_ReportsThisFact()
    {
        StreetcodeAdminFormDTO form = StreetcodeTestData.Form();
        form.Facts.Add(new FactUpdateCreateDto { Title = "Title", FactContent = "Content", ImageId = 10 });
        form.Facts.Add(new FactUpdateCreateDto { Title = string.Empty, FactContent = "Content", ImageId = 10 });

        var result = _validator.Validate(new CreateStreetcodeCommand(form));

        result.Errors.Should().ContainSingle().Which.PropertyName.Should().Be("Form.Facts[1].Title");
    }
}
