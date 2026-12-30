using System.Text.Json;
using FluentAssertions;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using Moq;
using Streetcode.WebApi.Middleware;
using Xunit;

namespace Streetcode.XUnitTest.Middleware;

public class ExceptionHandlingMiddlewareTests
{
    private const string SecretText = "Cannot open database Streetcode";

    private readonly Mock<ILogger<ExceptionHandlingMiddleware>> _loggerMock = new();
    private readonly DefaultHttpContext _context = new();

    public ExceptionHandlingMiddlewareTests()
    {
        _context.Response.Body = new MemoryStream();
    }

    [Fact]
    public async Task InvokeAsync_NoException_LeavesResponseUnchanged()
    {
        // Arrange
        var middleware = CreateMiddleware(context =>
        {
            context.Response.StatusCode = StatusCodes.Status204NoContent;
            return Task.CompletedTask;
        });

        // Act
        await middleware.InvokeAsync(_context);

        // Assert
        _context.Response.StatusCode.Should().Be(StatusCodes.Status204NoContent);
        _context.Response.Body.Length.Should().Be(0);
        _loggerMock.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task InvokeAsync_Exception_Returns500ProblemWithoutExceptionText()
    {
        // Arrange
        var middleware = CreateMiddleware(_ => throw new InvalidOperationException(SecretText));

        // Act
        await middleware.InvokeAsync(_context);

        // Assert
        var body = await ReadBodyAsync();
        var problem = JsonSerializer.Deserialize<ProblemDetails>(body);
        _context.Response.StatusCode.Should().Be(StatusCodes.Status500InternalServerError);
        _context.Response.ContentType.Should().Be("application/problem+json");
        problem!.Status.Should().Be(StatusCodes.Status500InternalServerError);
        problem.Extensions.Should().ContainKey("traceId");
        body.Should().NotContain(SecretText);
    }

    [Fact]
    public async Task InvokeAsync_Exception_LogsTheExceptionItself()
    {
        // Arrange
        var exception = new InvalidOperationException(SecretText);
        var middleware = CreateMiddleware(_ => throw exception);

        // Act
        await middleware.InvokeAsync(_context);

        // Assert
        _loggerMock.Verify(
            logger => logger.Log(
                LogLevel.Error,
                It.IsAny<EventId>(),
                It.IsAny<It.IsAnyType>(),
                exception,
                It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
            Times.Once);
    }

    [Fact]
    public async Task InvokeAsync_BadHttpRequestException_KeepsItsStatusCode()
    {
        // Arrange
        var middleware = CreateMiddleware(_ =>
            throw new BadHttpRequestException("Request body too large.", StatusCodes.Status413PayloadTooLarge));

        // Act
        await middleware.InvokeAsync(_context);

        // Assert
        _context.Response.StatusCode.Should().Be(StatusCodes.Status413PayloadTooLarge);
    }

    [Fact]
    public async Task InvokeAsync_ResponseAlreadyStarted_RethrowsTheException()
    {
        // Arrange
        var responseFeature = new Mock<IHttpResponseFeature>();
        responseFeature.Setup(feature => feature.HasStarted).Returns(true);
        _context.Features.Set(responseFeature.Object);
        var middleware = CreateMiddleware(_ => throw new InvalidOperationException(SecretText));

        // Act
        var act = () => middleware.InvokeAsync(_context);

        // Assert
        await act.Should().ThrowAsync<InvalidOperationException>();
    }

    [Fact]
    public async Task InvokeAsync_ClientClosedTheRequest_IsNotAnError()
    {
        // Arrange
        _context.RequestAborted = new CancellationToken(canceled: true);
        var middleware = CreateMiddleware(_ => throw new OperationCanceledException());

        // Act
        await middleware.InvokeAsync(_context);

        // Assert
        _context.Response.StatusCode.Should().NotBe(StatusCodes.Status500InternalServerError);
        _context.Response.Body.Length.Should().Be(0);
        VerifyLogged(LogLevel.Information, Times.Once());
        VerifyLogged(LogLevel.Error, Times.Never());
    }

    [Fact]
    public async Task InvokeAsync_CanceledWhileClientIsWaiting_Returns500AndLogsTheError()
    {
        // Arrange
        var middleware = CreateMiddleware(_ => throw new OperationCanceledException());

        // Act
        await middleware.InvokeAsync(_context);

        // Assert
        _context.Response.StatusCode.Should().Be(StatusCodes.Status500InternalServerError);
        VerifyLogged(LogLevel.Error, Times.Once());
    }

    private ExceptionHandlingMiddleware CreateMiddleware(RequestDelegate next)
    {
        return new ExceptionHandlingMiddleware(next, _loggerMock.Object);
    }

    private void VerifyLogged(LogLevel level, Times times)
    {
        _loggerMock.Verify(
            logger => logger.Log(
                level,
                It.IsAny<EventId>(),
                It.IsAny<It.IsAnyType>(),
                It.IsAny<Exception?>(),
                It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
            times);
    }

    private async Task<string> ReadBodyAsync()
    {
        _context.Response.Body.Position = 0;
        using var reader = new StreamReader(_context.Response.Body);
        return await reader.ReadToEndAsync();
    }
}
