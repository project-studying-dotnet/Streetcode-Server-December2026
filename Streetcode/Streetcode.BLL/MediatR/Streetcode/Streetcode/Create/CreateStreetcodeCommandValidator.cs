using FluentValidation;
using Streetcode.BLL.MediatR.Streetcode.Fact;

namespace Streetcode.BLL.MediatR.Streetcode.Streetcode.Create;

public class CreateStreetcodeCommandValidator : AbstractValidator<CreateStreetcodeCommand>
{
    public CreateStreetcodeCommandValidator()
    {
        RuleForEach(x => x.Form.Facts).SetValidator(new FactUpdateCreateDtoValidator());
    }
}
