using FluentValidation;
using Streetcode.BLL.DTO.Streetcode.TextContent.Fact;
using Streetcode.BLL.Enums;

namespace Streetcode.BLL.MediatR.Streetcode.Fact;

public class FactUpdateCreateDtoValidator : AbstractValidator<FactUpdateCreateDto>
{
    public FactUpdateCreateDtoValidator()
    {
        When(fact => fact.ModelState != ModelState.Deleted, () =>
        {
            RuleFor(fact => fact.Title).NotEmpty().MaximumLength(68);
            RuleFor(fact => fact.FactContent).NotEmpty().MaximumLength(600);
            RuleFor(fact => fact.ImageId).NotNull().GreaterThan(0);
            RuleFor(fact => fact.ImageDescription).MaximumLength(200);
        });
    }
}
