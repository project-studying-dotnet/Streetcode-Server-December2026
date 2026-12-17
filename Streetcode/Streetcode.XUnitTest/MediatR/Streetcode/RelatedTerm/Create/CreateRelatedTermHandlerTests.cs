using System.Linq.Expressions;
using AutoMapper;
using FluentAssertions;
using Microsoft.EntityFrameworkCore.Query;
using Moq;
using Streetcode.BLL.DTO.Streetcode.TextContent;
using Streetcode.BLL.Interfaces.Logging;
using Streetcode.BLL.MediatR.Streetcode.RelatedTerm.Create;
using Streetcode.DAL.Repositories.Interfaces.Base;
using Streetcode.DAL.Repositories.Interfaces.Streetcode.TextContent;
using Xunit;
using Entity = Streetcode.DAL.Entities.Streetcode.TextContent.RelatedTerm;

namespace Streetcode.XUnitTest.MediatR.Streetcode.RelatedTerm.Create;

public class CreateRelatedTermHandlerTests
{
    private readonly Mock<IRepositoryWrapper> _repositoryWrapperMock = new();
    private readonly Mock<IRelatedTermRepository> _relatedTermRepositoryMock = new();
    private readonly Mock<IMapper> _mapperMock = new();
    private readonly Mock<ILoggerService> _loggerMock = new();
    private readonly CreateRelatedTermHandler _handler;

    public CreateRelatedTermHandlerTests()
    {
        _repositoryWrapperMock
            .Setup(wrapper => wrapper.RelatedTermRepository)
            .Returns(_relatedTermRepositoryMock.Object);

        _handler = new CreateRelatedTermHandler(
            _repositoryWrapperMock.Object,
            _mapperMock.Object,
            _loggerMock.Object);
    }

    [Fact]
    public async Task Handle_ValidRequest_ReturnsOkWithMappedDto()
    {
        // Arrange
        var inputDto = new RelatedTermDTO { Id = 1, Word = "Термін", TermId = 10 };
        var command = new CreateRelatedTermCommand(inputDto);
        var entity = new Entity { Id = 1, Word = "Термін", TermId = 10 };
        var expectedDto = new RelatedTermDTO { Id = 1, Word = "Термін", TermId = 10 };

        _mapperMock
            .Setup(mapper => mapper.Map<Entity>(inputDto))
            .Returns(entity);

        SetupGetAllAsync(Enumerable.Empty<Entity>());

        _relatedTermRepositoryMock
            .Setup(repo => repo.Create(entity))
            .Returns(entity);

        _repositoryWrapperMock
            .Setup(repo => repo.SaveChangesAsync())
            .ReturnsAsync(1);

        _mapperMock
            .Setup(mapper => mapper.Map<RelatedTermDTO>(entity))
            .Returns(expectedDto);

        // Act
        var result = await _handler.Handle(command, CancellationToken.None);

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Value.Should().BeEquivalentTo(expectedDto);
        _relatedTermRepositoryMock.Verify(repo => repo.Create(entity), Times.Once);
        _repositoryWrapperMock.Verify(repo => repo.SaveChangesAsync(), Times.Once);
    }

    [Fact]
    public async Task Handle_EntityMappingReturnsNull_FailsAndLogsErrorBeforeReadingRepository()
    {
        // Arrange
        const string expectedError = "Cannot create new related word for a term!";
        var dto = new RelatedTermDTO { Word = "test", TermId = 10 };
        var command = new CreateRelatedTermCommand(dto);

        _mapperMock
            .Setup(mapper => mapper.Map<Entity>(dto))
            .Returns((Entity)null!);

        // Act
        var result = await _handler.Handle(command, CancellationToken.None);

        // Assert
        result.IsFailed.Should().BeTrue();
        result.Errors.Should().ContainSingle()
            .Which.Message.Should().Be(expectedError);
        _loggerMock.Verify(logger => logger.LogError(command, expectedError), Times.Once);
        _relatedTermRepositoryMock.VerifyNoOtherCalls();
        _repositoryWrapperMock.Verify(wrapper => wrapper.SaveChangesAsync(), Times.Never);
    }

    [Fact]
    public async Task Handle_DuplicateTermExists_ReturnsFailAndLogsError()
    {
        // Arrange
        const string expectedError = "Слово з цим визначенням уже існує";
        var dto = new RelatedTermDTO { Id = 1, Word = "Термін", TermId = 10 };
        var command = new CreateRelatedTermCommand(dto);
        var entity = new Entity { Id = 1, Word = "Термін", TermId = 10 };

        _mapperMock
            .Setup(mapper => mapper.Map<Entity>(dto))
            .Returns(entity);

        SetupGetAllAsync(new List<Entity> { new() { Id = 2, Word = "Термін", TermId = 10 } });

        // Act
        var result = await _handler.Handle(command, CancellationToken.None);

        // Assert
        result.IsFailed.Should().BeTrue();
        result.Errors.Should().ContainSingle()
            .Which.Message.Should().Be(expectedError);
        _loggerMock.Verify(logger => logger.LogError(command, expectedError), Times.Once);
        _relatedTermRepositoryMock.Verify(repo => repo.Create(It.IsAny<Entity>()), Times.Never);
        _repositoryWrapperMock.Verify(repo => repo.SaveChangesAsync(), Times.Never);
    }

    [Fact]
    public async Task Handle_GetAllAsyncReturnsNull_ReturnsFailAndLogsError()
    {
        // Arrange
        const string expectedError = "Слово з цим визначенням уже існує";
        var dto = new RelatedTermDTO { Id = 1, Word = "Термін", TermId = 10 };
        var command = new CreateRelatedTermCommand(dto);
        var entity = new Entity { Id = 1, Word = "Термін", TermId = 10 };

        _mapperMock
            .Setup(mapper => mapper.Map<Entity>(dto))
            .Returns(entity);

        SetupGetAllAsync(null);

        // Act
        var result = await _handler.Handle(command, CancellationToken.None);

        // Assert
        result.IsFailed.Should().BeTrue();
        result.Errors.Should().ContainSingle()
            .Which.Message.Should().Be(expectedError);
        _loggerMock.Verify(logger => logger.LogError(command, expectedError), Times.Once);
        _relatedTermRepositoryMock.Verify(repo => repo.Create(It.IsAny<Entity>()), Times.Never);
        _repositoryWrapperMock.Verify(repo => repo.SaveChangesAsync(), Times.Never);
    }

    [Fact]
    public async Task Handle_SaveChangesFails_ReturnsFailAndLogsError()
    {
        // Arrange
        const string expectedError = "Cannot save changes in the database after related word creation!";
        var dto = new RelatedTermDTO { Id = 1, Word = "Термін", TermId = 10 };
        var command = new CreateRelatedTermCommand(dto);
        var entity = new Entity { Id = 1, Word = "Термін", TermId = 10 };

        _mapperMock
            .Setup(mapper => mapper.Map<Entity>(dto))
            .Returns(entity);

        SetupGetAllAsync(Enumerable.Empty<Entity>());

        _relatedTermRepositoryMock
            .Setup(repo => repo.Create(entity))
            .Returns(entity);

        _repositoryWrapperMock
            .Setup(repo => repo.SaveChangesAsync())
            .ReturnsAsync(0);

        // Act
        var result = await _handler.Handle(command, CancellationToken.None);

        // Assert
        result.IsFailed.Should().BeTrue();
        result.Errors.Should().ContainSingle()
            .Which.Message.Should().Be(expectedError);
        _loggerMock.Verify(logger => logger.LogError(command, expectedError), Times.Once);
        _relatedTermRepositoryMock.Verify(repo => repo.Create(entity), Times.Once);
        _repositoryWrapperMock.Verify(repo => repo.SaveChangesAsync(), Times.Once);
    }

    [Theory]
    [InlineData(10, "test", true)]
    [InlineData(11, "test", false)]
    [InlineData(10, "other", false)]
    public async Task Handle_DuplicateLookup_MatchesBothTermIdAndWord(
        int candidateTermId, string candidateWord, bool expectedMatch)
    {
        // Arrange
        var dto = new RelatedTermDTO { Word = "test", TermId = 10 };
        var command = new CreateRelatedTermCommand(dto);
        Expression<Func<Entity, bool>>? capturedPredicate = null;

        _mapperMock
            .Setup(mapper => mapper.Map<Entity>(dto))
            .Returns(new Entity());

        _relatedTermRepositoryMock
            .Setup(repository => repository.GetAllAsync(
                It.IsAny<Expression<Func<Entity, bool>>>(),
                It.IsAny<Func<IQueryable<Entity>, IIncludableQueryable<Entity, object>>>()))
            .Callback((
                Expression<Func<Entity, bool>> predicate,
                Func<IQueryable<Entity>, IIncludableQueryable<Entity, object>>? _) =>
                capturedPredicate = predicate)
            .ReturnsAsync(Array.Empty<Entity>());

        // Act
        await _handler.Handle(command, CancellationToken.None);

        // Assert
        capturedPredicate.Should().NotBeNull();
        capturedPredicate!.Compile()(new Entity
        {
            TermId = candidateTermId,
            Word = candidateWord,
        }).Should().Be(expectedMatch);
    }

    [Fact]
    public async Task Handle_ResultMappingReturnsNull_ReturnsFailAndLogsError()
    {
        // Arrange
        const string expectedError = "Cannot map entity!";
        var dto = new RelatedTermDTO { Word = "test", TermId = 10 };
        var command = new CreateRelatedTermCommand(dto);
        var entity = new Entity { Word = dto.Word, TermId = dto.TermId };

        _mapperMock
            .Setup(mapper => mapper.Map<Entity>(dto))
            .Returns(entity);

        SetupGetAllAsync(Array.Empty<Entity>());

        _relatedTermRepositoryMock
            .Setup(repository => repository.Create(entity))
            .Returns(entity);

        _repositoryWrapperMock
            .Setup(wrapper => wrapper.SaveChangesAsync())
            .ReturnsAsync(1);

        _ = _mapperMock
            .Setup(mapper => mapper.Map<RelatedTermDTO>(entity))
            .Returns((RelatedTermDTO)null!);

        // Act
        var result = await _handler.Handle(command, CancellationToken.None);

        // Assert
        result.IsFailed.Should().BeTrue();
        result.Errors.Should().ContainSingle()
            .Which.Message.Should().Be(expectedError);
        _loggerMock.Verify(logger => logger.LogError(command, expectedError), Times.Once);
        _relatedTermRepositoryMock.Verify(repository => repository.Create(entity), Times.Once);
        _repositoryWrapperMock.Verify(wrapper => wrapper.SaveChangesAsync(), Times.Once);
    }

    private void SetupGetAllAsync(IEnumerable<Entity>? terms)
    {
        _relatedTermRepositoryMock
            .Setup(repo => repo.GetAllAsync(
                It.IsAny<Expression<Func<Entity, bool>>>(),
                It.IsAny<Func<IQueryable<Entity>, IIncludableQueryable<Entity, object>>>()))
            .ReturnsAsync(terms!);
    }
}
