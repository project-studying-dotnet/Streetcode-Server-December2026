using Ardalis.Specification;
using AutoMapper;
using FluentAssertions;
using Moq;
using Streetcode.BLL.DTO.Streetcode.TextContent;
using Streetcode.BLL.Interfaces.Logging;
using Streetcode.BLL.MediatR.Streetcode.RelatedTerm.GetAllByTermId;
using Streetcode.DAL.Repositories.Interfaces.Base;
using Streetcode.DAL.Repositories.Interfaces.Streetcode.TextContent;
using Xunit;
using Entity = Streetcode.DAL.Entities.Streetcode.TextContent.RelatedTerm;

namespace Streetcode.XUnitTest.MediatR.Streetcode.RelatedTerm.GetAllByTermId;

public class GetAllRelatedTermsByTermIdHandlerTests
{
    private readonly Mock<IMapper> _mapperMock = new();
    private readonly Mock<IRepositoryWrapper> _repositoryWrapperMock = new();
    private readonly Mock<IRelatedTermRepository> _relatedTermRepositoryMock = new();
    private readonly Mock<ILoggerService> _loggerMock = new();
    private readonly GetAllRelatedTermsByTermIdHandler _handler;

    public GetAllRelatedTermsByTermIdHandlerTests()
    {
        _repositoryWrapperMock
            .Setup(wrapper => wrapper.RelatedTermRepository)
            .Returns(_relatedTermRepositoryMock.Object);

        _handler = new GetAllRelatedTermsByTermIdHandler(
            _mapperMock.Object,
            _repositoryWrapperMock.Object,
            _loggerMock.Object);
    }

    [Fact]
    public async Task Handle_ExistingTerms_ReturnsOkWithMappedDtos()
    {
        // Arrange
        var query = new GetAllRelatedTermsByTermIdQuery(5);
        var entities = new List<Entity>
        {
            new() { Id = 1, Word = "Слово 1", TermId = 5 },
            new() { Id = 2, Word = "Слово 2", TermId = 5 }
        };
        var expectedDtos = new List<RelatedTermDTO>
        {
            new() { Id = 1, Word = "Слово 1", TermId = 5 },
            new() { Id = 2, Word = "Слово 2", TermId = 5 }
        };

        SetupRelatedTerms(entities);

        _mapperMock
            .Setup(mapper => mapper.Map<IEnumerable<RelatedTermDTO>>(entities))
            .Returns(expectedDtos);

        // Act
        var result = await _handler.Handle(query, CancellationToken.None);

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Value.Should().BeEquivalentTo(expectedDtos);
    }

    [Theory]
    [InlineData(5, 5, true)]
    [InlineData(5, 99, false)]
    public async Task Handle_FilterPredicate_MatchesRequestedTermId(
        int requestedTermId, int entityTermId, bool expectedMatch)
    {
        // Arrange
        var query = new GetAllRelatedTermsByTermIdQuery(requestedTermId);
        ISpecification<Entity>? capturedSpecification = null;

        _relatedTermRepositoryMock
            .Setup(repo => repo.GetAllBySpecAsync(It.IsAny<ISpecification<Entity>>()))
            .Callback((ISpecification<Entity> specification) => capturedSpecification = specification)
            .ReturnsAsync(Array.Empty<Entity>());

        _mapperMock
            .Setup(mapper => mapper.Map<IEnumerable<RelatedTermDTO>>(It.IsAny<IEnumerable<Entity>>()))
            .Returns(Array.Empty<RelatedTermDTO>());

        // Act
        await _handler.Handle(query, CancellationToken.None);

        // Assert
        capturedSpecification.Should().NotBeNull();
        capturedSpecification!.IsSatisfiedBy(new Entity { TermId = entityTermId }).Should().Be(expectedMatch);
    }

    [Fact]
    public async Task Handle_RepositoryReturnsNull_ReturnsFailAndLogsError()
    {
        // Arrange
        const string expectedError = "Cannot get words by term id";
        var query = new GetAllRelatedTermsByTermIdQuery(5);

        SetupRelatedTerms(null);

        // Act
        var result = await _handler.Handle(query, CancellationToken.None);

        // Assert
        result.IsFailed.Should().BeTrue();
        result.Errors.Should().ContainSingle()
            .Which.Message.Should().Be(expectedError);
        _loggerMock.Verify(logger => logger.LogError(query, expectedError), Times.Once);
    }

    [Fact]
    public async Task Handle_MappingReturnsNull_ReturnsFailAndLogsError()
    {
        // Arrange
        const string expectedError = "Cannot create DTOs for related words!";
        var query = new GetAllRelatedTermsByTermIdQuery(5);
        var entities = new List<Entity> { new() { Id = 1, Word = "Слово 1", TermId = 5 } };

        SetupRelatedTerms(entities);

        _mapperMock
            .Setup(mapper => mapper.Map<IEnumerable<RelatedTermDTO>>(entities))
            .Returns((IEnumerable<RelatedTermDTO>)null!);

        // Act
        var result = await _handler.Handle(query, CancellationToken.None);

        // Assert
        result.IsFailed.Should().BeTrue();
        result.Errors.Should().ContainSingle()
            .Which.Message.Should().Be(expectedError);
        _loggerMock.Verify(logger => logger.LogError(query, expectedError), Times.Once);
    }

    private void SetupRelatedTerms(IEnumerable<Entity>? terms)
    {
        _relatedTermRepositoryMock
            .Setup(repo => repo.GetAllBySpecAsync(It.IsAny<ISpecification<Entity>>()))
            .ReturnsAsync(terms!);
    }
}