using System.Linq.Expressions;
using AutoMapper;
using FluentAssertions;
using Microsoft.EntityFrameworkCore.Query;
using Moq;
using Streetcode.BLL.DTO.Streetcode.TextContent;
using Streetcode.BLL.Interfaces.Logging;
using Streetcode.BLL.MediatR.Streetcode.RelatedTerm.Delete;
using Streetcode.DAL.Repositories.Interfaces.Base;
using Streetcode.DAL.Repositories.Interfaces.Streetcode.TextContent;
using Xunit;
using Entity = Streetcode.DAL.Entities.Streetcode.TextContent.RelatedTerm;

namespace Streetcode.XUnitTest.MediatR.Streetcode.RelatedTerm.Delete;

public class DeleteRelatedTermHandlerTests
{
    private readonly Mock<IRepositoryWrapper> _repositoryWrapperMock = new();
    private readonly Mock<IRelatedTermRepository> _relatedTermRepositoryMock = new();
    private readonly Mock<IMapper> _mapperMock = new();
    private readonly Mock<ILoggerService> _loggerMock = new();
    private readonly DeleteRelatedTermHandler _handler;

    public DeleteRelatedTermHandlerTests()
    {
        _repositoryWrapperMock
            .Setup(wrapper => wrapper.RelatedTermRepository)
            .Returns(_relatedTermRepositoryMock.Object);

        _handler = new DeleteRelatedTermHandler(
            _repositoryWrapperMock.Object,
            _mapperMock.Object,
            _loggerMock.Object);
    }

    [Fact]
    public async Task Handle_ExistingTermAndSaved_ReturnsOkWithMappedDto()
    {
        // Arrange
        var command = new DeleteRelatedTermCommand("Козак");
        var entity = new Entity { Id = 1, Word = "Козак", TermId = 10 };
        var expectedDto = new RelatedTermDTO { Id = 1, Word = "Козак", TermId = 10 };

        SetupGetFirstOrDefaultAsync(entity);

        _repositoryWrapperMock
            .Setup(wrapper => wrapper.SaveChangesAsync())
            .ReturnsAsync(1);

        _mapperMock
            .Setup(mapper => mapper.Map<RelatedTermDTO>(entity))
            .Returns(expectedDto);

        // Act
        var result = await _handler.Handle(command, CancellationToken.None);

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Value.Should().BeEquivalentTo(expectedDto);
        _relatedTermRepositoryMock.Verify(repo => repo.Delete(entity), Times.Once);
        _repositoryWrapperMock.Verify(wrapper => wrapper.SaveChangesAsync(), Times.Once);
    }

    [Theory]
    [InlineData("козак", "Козак", true)]
    [InlineData("КОЗАК", "козак", true)]
    [InlineData("інше", "Козак", false)]
    public async Task Handle_LookupPredicate_MatchesWordCaseInsensitively(
        string requestWord, string entityWord, bool expectedMatch)
    {
        // Arrange
        var command = new DeleteRelatedTermCommand(requestWord);
        Expression<Func<Entity, bool>>? capturedPredicate = null;

        _relatedTermRepositoryMock
            .Setup(repo => repo.GetFirstOrDefaultAsync(
                It.IsAny<Expression<Func<Entity, bool>>>(),
                It.IsAny<Func<IQueryable<Entity>, IIncludableQueryable<Entity, object>>>()))
            .Callback((
                Expression<Func<Entity, bool>> predicate,
                Func<IQueryable<Entity>, IIncludableQueryable<Entity, object>>? _) =>
                capturedPredicate = predicate)
            .ReturnsAsync((Entity?)null);

        // Act
        await _handler.Handle(command, CancellationToken.None);

        // Assert
        capturedPredicate.Should().NotBeNull();
        capturedPredicate!.Compile()(new Entity { Word = entityWord }).Should().Be(expectedMatch);
    }

    [Fact]
    public async Task Handle_TermNotFound_ReturnsFailAndLogsErrorWithoutDeleting()
    {
        // Arrange
        var command = new DeleteRelatedTermCommand("Невідоме");
        string expectedError = $"Cannot find a related term: {command.word}";

        SetupGetFirstOrDefaultAsync(null);

        // Act
        var result = await _handler.Handle(command, CancellationToken.None);

        // Assert
        result.IsFailed.Should().BeTrue();
        result.Errors.Should().ContainSingle()
            .Which.Message.Should().Be(expectedError);
        _loggerMock.Verify(logger => logger.LogError(command, expectedError), Times.Once);
        _relatedTermRepositoryMock.Verify(repo => repo.Delete(It.IsAny<Entity>()), Times.Never);
        _repositoryWrapperMock.Verify(wrapper => wrapper.SaveChangesAsync(), Times.Never);
    }

    [Fact]
    public async Task Handle_SaveChangesFails_ReturnsFailAndLogsError()
    {
        // Arrange
        const string expectedError = "Failed to delete a related term";
        var command = new DeleteRelatedTermCommand("Козак");
        var entity = new Entity { Id = 1, Word = "Козак", TermId = 10 };

        SetupGetFirstOrDefaultAsync(entity);

        _repositoryWrapperMock
            .Setup(wrapper => wrapper.SaveChangesAsync())
            .ReturnsAsync(0);

        _mapperMock
            .Setup(mapper => mapper.Map<RelatedTermDTO>(entity))
            .Returns(new RelatedTermDTO { Id = 1, Word = "Козак", TermId = 10 });

        // Act
        var result = await _handler.Handle(command, CancellationToken.None);

        // Assert
        result.IsFailed.Should().BeTrue();
        result.Errors.Should().ContainSingle()
            .Which.Message.Should().Be(expectedError);
        _loggerMock.Verify(logger => logger.LogError(command, expectedError), Times.Once);
        _relatedTermRepositoryMock.Verify(repo => repo.Delete(entity), Times.Once);
        _repositoryWrapperMock.Verify(wrapper => wrapper.SaveChangesAsync(), Times.Once);
    }

    [Fact]
    public async Task Handle_DtoMappingReturnsNull_ReturnsFailAndLogsError()
    {
        // Arrange
        const string expectedError = "Failed to delete a related term";
        var command = new DeleteRelatedTermCommand("Козак");
        var entity = new Entity { Id = 1, Word = "Козак", TermId = 10 };

        SetupGetFirstOrDefaultAsync(entity);

        _repositoryWrapperMock
            .Setup(wrapper => wrapper.SaveChangesAsync())
            .ReturnsAsync(1);

        _mapperMock
            .Setup(mapper => mapper.Map<RelatedTermDTO>(entity))
            .Returns((RelatedTermDTO)null!);

        // Act
        var result = await _handler.Handle(command, CancellationToken.None);

        // Assert
        result.IsFailed.Should().BeTrue();
        result.Errors.Should().ContainSingle()
            .Which.Message.Should().Be(expectedError);
        _loggerMock.Verify(logger => logger.LogError(command, expectedError), Times.Once);
        _relatedTermRepositoryMock.Verify(repo => repo.Delete(entity), Times.Once);
        _repositoryWrapperMock.Verify(wrapper => wrapper.SaveChangesAsync(), Times.Once);
    }

    private void SetupGetFirstOrDefaultAsync(Entity? entity)
    {
        _relatedTermRepositoryMock
            .Setup(repo => repo.GetFirstOrDefaultAsync(
                It.IsAny<Expression<Func<Entity, bool>>>(),
                It.IsAny<Func<IQueryable<Entity>, IIncludableQueryable<Entity, object>>>()))
            .ReturnsAsync(entity);
    }
}