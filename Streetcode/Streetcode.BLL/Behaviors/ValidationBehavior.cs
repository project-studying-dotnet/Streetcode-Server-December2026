using FluentResults;
using FluentValidation;
using MediatR;
using Streetcode.BLL.Interfaces.Logging;

namespace Streetcode.BLL.Behaviors;

public class ValidationBehavior<TRequest, TResponse> : IPipelineBehavior<TRequest, TResponse>
    where TRequest : IRequest<TResponse>
    where TResponse : ResultBase, new()
{
    private readonly IEnumerable<IValidator<TRequest>> _validators;
    private readonly ILoggerService _logger;

    public ValidationBehavior(IEnumerable<IValidator<TRequest>> validators, ILoggerService logger)
    {
        _validators = validators;
        _logger = logger;
    }

    public async Task<TResponse> Handle(TRequest request, RequestHandlerDelegate<TResponse> next, CancellationToken cancellationToken)
    {
        var errors = new List<Error>();

        foreach (var validator in _validators)
        {
            var validation = await validator.ValidateAsync(request, cancellationToken);
            errors.AddRange(validation.Errors.Select(e => new Error(e.ErrorMessage)));
        }

        if (errors.Count == 0)
        {
            return await next();
        }

        _logger.LogError(request!, string.Join("; ", errors.Select(e => e.Message)));

        var response = new TResponse();
        response.Reasons.AddRange(errors);
        return response;
    }
}