using FluentValidation;
using Streetcode.BLL.MediatR.Streetcode.Fact;

namespace Streetcode.BLL.MediatR.Streetcode.Streetcode.Update;

public class UpdateStreetcodeCommandValidator : AbstractValidator<UpdateStreetcodeCommand>
{
    public UpdateStreetcodeCommandValidator()
    {
        RuleForEach(x => x.Form.Facts).SetValidator(new FactUpdateCreateDtoValidator());
    }
}
