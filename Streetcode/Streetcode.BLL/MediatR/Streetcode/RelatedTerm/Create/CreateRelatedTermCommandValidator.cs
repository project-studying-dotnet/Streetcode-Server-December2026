using FluentValidation;

namespace Streetcode.BLL.MediatR.Streetcode.RelatedTerm.Create;

public class CreateRelatedTermCommandValidator : AbstractValidator<CreateRelatedTermCommand>
{
    public CreateRelatedTermCommandValidator()
    {
        RuleFor(x => x.RelatedTerm).NotNull();

        When(x => x.RelatedTerm is not null, () =>
        {
            RuleFor(x => x.RelatedTerm.Word).NotEmpty().MaximumLength(50);
            RuleFor(x => x.RelatedTerm.TermId).GreaterThan(0);
        });
    }
}
