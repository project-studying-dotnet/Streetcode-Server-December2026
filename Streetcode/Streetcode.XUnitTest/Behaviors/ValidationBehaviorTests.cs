using FluentAssertions;
using FluentResults;
using FluentValidation;
using MediatR;
using Moq;
using Streetcode.BLL.Behaviors;
using Streetcode.BLL.Interfaces.Logging;
using Xunit;

namespace Streetcode.XUnitTest.Behaviors;

public class ValidationBehaviorTests
{
    [Theory]
    [InlineData("word", true)]
    [InlineData("", false)]
    public async Task Handle_CallsNextOnlyForValidRequest(string name, bool isValid)
    {
        var validator = new InlineValidator<TestRequest>();
        validator.RuleFor(x => x.Name).NotEmpty();
        var behavior = new ValidationBehavior<TestRequest, Result<Unit>>(
            new[] { validator },
            new Mock<ILoggerService>().Object);
        var nextCalled = false;

        var result = await behavior.Handle(
            new TestRequest(name),
            () =>
            {
                nextCalled = true;
                return Task.FromResult(Result.Ok(Unit.Value));
            },
            CancellationToken.None);

        nextCalled.Should().Be(isValid);
        result.IsSuccess.Should().Be(isValid);
    }

    public record TestRequest(string Name) : IRequest<Result<Unit>>;
}