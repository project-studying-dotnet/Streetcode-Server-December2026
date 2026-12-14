using System.Linq.Expressions;
using AutoMapper;
using FluentAssertions;
using Microsoft.EntityFrameworkCore.Query;
using Moq;
using Streetcode.BLL.DTO.Streetcode.TextContent.Text;
using Streetcode.BLL.Interfaces.Logging;
using Streetcode.BLL.MediatR.Streetcode.Text.GetById;
using Streetcode.DAL.Repositories.Interfaces.Base;
using Streetcode.DAL.Repositories.Interfaces.Streetcode.TextContent;
using Xunit;
using TextEntity = Streetcode.DAL.Entities.Streetcode.TextContent.Text;

namespace Streetcode.XUnitTest.MediatR.Streetcode.Text.GetById;

public class GetTextByIdHandlerTests
{
    private const int TextId = 42;

    private readonly Mock<IRepositoryWrapper> _repositoryWrapperMock = new();
    private readonly Mock<ITextRepository> _textRepositoryMock = new();
    private readonly Mock<IMapper> _mapperMock = new();
    private readonly Mock<ILoggerService> _loggerMock = new();
    private readonly GetTextByIdHandler _handler;

    public GetTextByIdHandlerTests()
    {
        _repositoryWrapperMock
            .Setup(wrapper => wrapper.TextRepository)
            .Returns(_textRepositoryMock.Object);

        _handler = new GetTextByIdHandler(
            _repositoryWrapperMock.Object,
            _mapperMock.Object,
            _loggerMock.Object);
    }

    [Fact]
    public async Task Handle_TextExists_ReturnsOkWithMappedText()
    {
        // Arrange
        var text = new TextEntity { Id = TextId, Title = "Title", TextContent = "Content", StreetcodeId = 1 };
        var textDto = new TextDTO { Id = TextId, Title = "Title", TextContent = "Content", StreetcodeId = 1 };

        SetupGetFirstOrDefaultAsync(text);
        _mapperMock
            .Setup(mapper => mapper.Map<TextDTO>(text))
            .Returns(textDto);

        // Act
        var result = await _handler.Handle(new GetTextByIdQuery(TextId), CancellationToken.None);

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Value.Should().BeSameAs(textDto);
        _loggerMock.Verify(
            logger => logger.LogError(It.IsAny<object>(), It.IsAny<string>()),
            Times.Never);
    }

    [Fact]
    public async Task Handle_TextNotFound_ReturnsFailWithIdAndLogsError()
    {
        // Arrange
        var expectedError = $"Cannot find any text with corresponding id: {TextId}";
        var query = new GetTextByIdQuery(TextId);

        SetupGetFirstOrDefaultAsync(null);

        // Act
        var result = await _handler.Handle(query, CancellationToken.None);

        // Assert
        result.IsFailed.Should().BeTrue();
        result.Errors.Should().ContainSingle()
            .Which.Message.Should().Be(expectedError);
        _loggerMock.Verify(logger => logger.LogError(query, expectedError), Times.Once);
        _mapperMock.Verify(
            mapper => mapper.Map<TextDTO>(It.IsAny<object>()),
            Times.Never);
    }

    [Fact]
    public async Task Handle_AnyRequest_SearchesTextByRequestId()
    {
        // Arrange
        Expression<Func<TextEntity, bool>>? capturedPredicate = null;

        _textRepositoryMock
            .Setup(repository => repository.GetFirstOrDefaultAsync(
                It.IsAny<Expression<Func<TextEntity, bool>>>(),
                It.IsAny<Func<IQueryable<TextEntity>, IIncludableQueryable<TextEntity, object>>>()))
            .Callback((
                Expression<Func<TextEntity, bool>>? predicate,
                Func<IQueryable<TextEntity>, IIncludableQueryable<TextEntity, object>>? include) =>
                capturedPredicate = predicate)
            .ReturnsAsync((TextEntity?)null);

        // Act
        await _handler.Handle(new GetTextByIdQuery(TextId), CancellationToken.None);

        // Assert
        capturedPredicate.Should().NotBeNull();
        var matches = capturedPredicate!.Compile();
        matches(new TextEntity { Id = TextId }).Should().BeTrue();
        matches(new TextEntity { Id = TextId + 1 }).Should().BeFalse();
    }

    private void SetupGetFirstOrDefaultAsync(TextEntity? text)
    {
        // Same Moq overload trap as GetAllAsync: pass both optional arguments explicitly.
        _textRepositoryMock
            .Setup(repository => repository.GetFirstOrDefaultAsync(
                It.IsAny<Expression<Func<TextEntity, bool>>>(),
                It.IsAny<Func<IQueryable<TextEntity>, IIncludableQueryable<TextEntity, object>>>()))
            .ReturnsAsync(text);
    }
}
