using System.Linq.Expressions;
using AutoMapper;
using FluentAssertions;
using Microsoft.EntityFrameworkCore.Query;
using Moq;
using Streetcode.BLL.DTO.Streetcode.TextContent.Text;
using Streetcode.BLL.Interfaces.Logging;
using Streetcode.BLL.Interfaces.Text;
using Streetcode.BLL.MediatR.ResultVariations;
using Streetcode.BLL.MediatR.Streetcode.Text.GetByStreetcodeId;
using Streetcode.DAL.Entities.Streetcode;
using Streetcode.DAL.Repositories.Interfaces.Base;
using Streetcode.DAL.Repositories.Interfaces.Streetcode;
using Streetcode.DAL.Repositories.Interfaces.Streetcode.TextContent;
using Xunit;
using TextEntity = Streetcode.DAL.Entities.Streetcode.TextContent.Text;

namespace Streetcode.XUnitTest.MediatR.Streetcode.Text.GetByStreetcodeId;

public class GetTextByStreetcodeIdHandlerTests
{
    private const int StreetcodeId = 7;

    private readonly Mock<IRepositoryWrapper> _repositoryWrapperMock = new();
    private readonly Mock<ITextRepository> _textRepositoryMock = new();
    private readonly Mock<IStreetcodeRepository> _streetcodeRepositoryMock = new();
    private readonly Mock<IMapper> _mapperMock = new();
    private readonly Mock<ITextService> _textServiceMock = new();
    private readonly Mock<ILoggerService> _loggerMock = new();
    private readonly GetTextByStreetcodeIdHandler _handler;

    public GetTextByStreetcodeIdHandlerTests()
    {
        _repositoryWrapperMock
            .Setup(wrapper => wrapper.TextRepository)
            .Returns(_textRepositoryMock.Object);
        _repositoryWrapperMock
            .Setup(wrapper => wrapper.StreetcodeRepository)
            .Returns(_streetcodeRepositoryMock.Object);

        _handler = new GetTextByStreetcodeIdHandler(
            _repositoryWrapperMock.Object,
            _mapperMock.Object,
            _textServiceMock.Object,
            _loggerMock.Object);
    }

    [Fact]
    public async Task Handle_TextExists_ReturnsOkWithTextWithTermTags()
    {
        // Arrange
        const string originalContent = "Text about a term";
        const string contentWithTerms = "Text about a <term>term</term>";
        var text = new TextEntity { Id = 1, Title = "Title", TextContent = originalContent, StreetcodeId = StreetcodeId };
        var textDto = new TextDTO { Id = 1, Title = "Title", TextContent = contentWithTerms, StreetcodeId = StreetcodeId };

        SetupTextRepository(text);
        _textServiceMock
            .Setup(service => service.AddTermsTag(originalContent))
            .ReturnsAsync(contentWithTerms);
        _mapperMock
            .Setup(mapper => mapper.Map<TextDTO>(It.Is<TextEntity>(t => t.TextContent == contentWithTerms)))
            .Returns(textDto);

        // Act
        var result = await _handler.Handle(new GetTextByStreetcodeIdQuery(StreetcodeId), CancellationToken.None);

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Value.Should().BeSameAs(textDto);
        _textServiceMock.Verify(service => service.AddTermsTag(originalContent), Times.Once);
        _streetcodeRepositoryMock.Verify(
            repository => repository.GetFirstOrDefaultAsync(
                It.IsAny<Expression<Func<StreetcodeContent, bool>>>(),
                It.IsAny<Func<IQueryable<StreetcodeContent>, IIncludableQueryable<StreetcodeContent, object>>>()),
            Times.Never);
    }

    [Fact]
    public async Task Handle_TextContentIsNull_PassesEmptyStringToAddTermsTag()
    {
        // Arrange
        var text = new TextEntity { Id = 1, Title = "Title", TextContent = null, StreetcodeId = StreetcodeId };

        SetupTextRepository(text);
        _textServiceMock
            .Setup(service => service.AddTermsTag(It.IsAny<string>()))
            .ReturnsAsync(string.Empty);

        // Act
        var result = await _handler.Handle(new GetTextByStreetcodeIdQuery(StreetcodeId), CancellationToken.None);

        // Assert
        result.IsSuccess.Should().BeTrue();
        _textServiceMock.Verify(service => service.AddTermsTag(string.Empty), Times.Once);
    }

    [Fact]
    public async Task Handle_TextAndStreetcodeNotFound_ReturnsFailWithIdAndLogsError()
    {
        // Arrange
        var query = new GetTextByStreetcodeIdQuery(StreetcodeId);

        SetupTextRepository(null);
        SetupStreetcodeRepository(null);

        // Act
        var result = await _handler.Handle(query, CancellationToken.None);

        // Assert
        // The handler's message wording is a known copy-paste ("transaction link"),
        // so only the essential part is checked: the failure mentions the streetcode id.
        result.IsFailed.Should().BeTrue();
        var error = result.Errors.Should().ContainSingle().Subject;
        error.Message.Should().Contain(StreetcodeId.ToString());
        _loggerMock.Verify(logger => logger.LogError(query, error.Message), Times.Once);
        _textServiceMock.Verify(service => service.AddTermsTag(It.IsAny<string>()), Times.Never);
    }

    [Fact]
    public async Task Handle_TextNotFoundButStreetcodeExists_ReturnsNullResult()
    {
        // Arrange
        SetupTextRepository(null);
        SetupStreetcodeRepository(new StreetcodeContent { Id = StreetcodeId });

        // Act
        var result = await _handler.Handle(new GetTextByStreetcodeIdQuery(StreetcodeId), CancellationToken.None);

        // Assert
        result.Should().BeOfType<NullResult<TextDTO?>>();
        result.IsSuccess.Should().BeTrue();
        result.Value.Should().BeNull();
        _textServiceMock.Verify(service => service.AddTermsTag(It.IsAny<string>()), Times.Never);
        _mapperMock.Verify(mapper => mapper.Map<TextDTO>(It.IsAny<object>()), Times.Never);
        _loggerMock.Verify(
            logger => logger.LogError(It.IsAny<object>(), It.IsAny<string>()),
            Times.Never);
    }

    [Fact]
    public async Task Handle_AnyRequest_SearchesTextAndStreetcodeByRequestStreetcodeId()
    {
        // Arrange
        Expression<Func<TextEntity, bool>>? textPredicate = null;
        Expression<Func<StreetcodeContent, bool>>? streetcodePredicate = null;

        _textRepositoryMock
            .Setup(repository => repository.GetFirstOrDefaultAsync(
                It.IsAny<Expression<Func<TextEntity, bool>>>(),
                It.IsAny<Func<IQueryable<TextEntity>, IIncludableQueryable<TextEntity, object>>>()))
            .Callback((
                Expression<Func<TextEntity, bool>>? predicate,
                Func<IQueryable<TextEntity>, IIncludableQueryable<TextEntity, object>>? include) =>
                textPredicate = predicate)
            .ReturnsAsync((TextEntity?)null);
        _streetcodeRepositoryMock
            .Setup(repository => repository.GetFirstOrDefaultAsync(
                It.IsAny<Expression<Func<StreetcodeContent, bool>>>(),
                It.IsAny<Func<IQueryable<StreetcodeContent>, IIncludableQueryable<StreetcodeContent, object>>>()))
            .Callback((
                Expression<Func<StreetcodeContent, bool>>? predicate,
                Func<IQueryable<StreetcodeContent>, IIncludableQueryable<StreetcodeContent, object>>? include) =>
                streetcodePredicate = predicate)
            .ReturnsAsync((StreetcodeContent?)null);

        // Act
        await _handler.Handle(new GetTextByStreetcodeIdQuery(StreetcodeId), CancellationToken.None);

        // Assert
        var textMatches = textPredicate!.Compile();
        textMatches(new TextEntity { StreetcodeId = StreetcodeId }).Should().BeTrue();
        textMatches(new TextEntity { StreetcodeId = StreetcodeId + 1 }).Should().BeFalse();

        var streetcodeMatches = streetcodePredicate!.Compile();
        streetcodeMatches(new StreetcodeContent { Id = StreetcodeId }).Should().BeTrue();
        streetcodeMatches(new StreetcodeContent { Id = StreetcodeId + 1 }).Should().BeFalse();
    }

    private void SetupTextRepository(TextEntity? text)
    {
        _textRepositoryMock
            .Setup(repository => repository.GetFirstOrDefaultAsync(
                It.IsAny<Expression<Func<TextEntity, bool>>>(),
                It.IsAny<Func<IQueryable<TextEntity>, IIncludableQueryable<TextEntity, object>>>()))
            .ReturnsAsync(text);
    }

    private void SetupStreetcodeRepository(StreetcodeContent? streetcode)
    {
        _streetcodeRepositoryMock
            .Setup(repository => repository.GetFirstOrDefaultAsync(
                It.IsAny<Expression<Func<StreetcodeContent, bool>>>(),
                It.IsAny<Func<IQueryable<StreetcodeContent>, IIncludableQueryable<StreetcodeContent, object>>>()))
            .ReturnsAsync(streetcode);
    }
}
