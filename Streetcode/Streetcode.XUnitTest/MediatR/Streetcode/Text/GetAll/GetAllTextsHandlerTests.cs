using System.Linq.Expressions;
using AutoMapper;
using FluentAssertions;
using Microsoft.EntityFrameworkCore.Query;
using Moq;
using Streetcode.BLL.DTO.Streetcode.TextContent.Text;
using Streetcode.BLL.Interfaces.Logging;
using Streetcode.BLL.MediatR.Streetcode.Text.GetAll;
using Streetcode.DAL.Repositories.Interfaces.Base;
using Streetcode.DAL.Repositories.Interfaces.Streetcode.TextContent;
using Xunit;
using TextEntity = Streetcode.DAL.Entities.Streetcode.TextContent.Text;

namespace Streetcode.XUnitTest.MediatR.Streetcode.Text.GetAll;

public class GetAllTextsHandlerTests
{
    private readonly Mock<IRepositoryWrapper> _repositoryWrapperMock = new();
    private readonly Mock<ITextRepository> _textRepositoryMock = new();
    private readonly Mock<IMapper> _mapperMock = new();
    private readonly Mock<ILoggerService> _loggerMock = new();
    private readonly GetAllTextsHandler _handler;

    public GetAllTextsHandlerTests()
    {
        _repositoryWrapperMock
            .Setup(wrapper => wrapper.TextRepository)
            .Returns(_textRepositoryMock.Object);

        _handler = new GetAllTextsHandler(
            _repositoryWrapperMock.Object,
            _mapperMock.Object,
            _loggerMock.Object);
    }

    [Fact]
    public async Task Handle_TextsExist_ReturnsOkWithMappedTexts()
    {
        // Arrange
        var texts = new List<TextEntity>
        {
            new() { Id = 1, Title = "First", TextContent = "First text", StreetcodeId = 1 },
            new() { Id = 2, Title = "Second", TextContent = "Second text", StreetcodeId = 2 },
        };
        var textDtos = new List<TextDTO>
        {
            new() { Id = 1, Title = "First", TextContent = "First text", StreetcodeId = 1 },
            new() { Id = 2, Title = "Second", TextContent = "Second text", StreetcodeId = 2 },
        };

        SetupGetAllAsync(texts);
        _mapperMock
            .Setup(mapper => mapper.Map<IEnumerable<TextDTO>>(texts))
            .Returns(textDtos);

        // Act
        var result = await _handler.Handle(new GetAllTextsQuery(), CancellationToken.None);

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Value.Should().BeSameAs(textDtos);
        _loggerMock.Verify(
            logger => logger.LogError(It.IsAny<object>(), It.IsAny<string>()),
            Times.Never);
    }

    [Fact]
    public async Task Handle_RepositoryReturnsNull_ReturnsFailAndLogsError()
    {
        // Arrange
        const string expectedError = "Cannot find any text";
        var query = new GetAllTextsQuery();

        SetupGetAllAsync(null);

        // Act
        var result = await _handler.Handle(query, CancellationToken.None);

        // Assert
        result.IsFailed.Should().BeTrue();
        result.Errors.Should().ContainSingle()
            .Which.Message.Should().Be(expectedError);
        _loggerMock.Verify(logger => logger.LogError(query, expectedError), Times.Once);
        _mapperMock.Verify(
            mapper => mapper.Map<IEnumerable<TextDTO>>(It.IsAny<object>()),
            Times.Never);
    }

    private void SetupGetAllAsync(IEnumerable<TextEntity>? texts)
    {
        // The handler calls GetAllAsync() without arguments, i.e. the (predicate, include)
        // overload. Moq expressions cannot omit optional parameters, so both are explicit.
        _textRepositoryMock
            .Setup(repository => repository.GetAllAsync(
                It.IsAny<Expression<Func<TextEntity, bool>>>(),
                It.IsAny<Func<IQueryable<TextEntity>, IIncludableQueryable<TextEntity, object>>>()))
            .ReturnsAsync(texts!);
    }
}
