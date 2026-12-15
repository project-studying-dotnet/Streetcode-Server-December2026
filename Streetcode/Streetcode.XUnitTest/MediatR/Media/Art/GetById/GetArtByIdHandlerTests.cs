using System.Linq.Expressions;
using AutoMapper;
using FluentAssertions;
using Microsoft.EntityFrameworkCore.Query;
using Moq;
using Repositories.Interfaces;
using Streetcode.BLL.DTO.Media.Art;
using Streetcode.BLL.Interfaces.Logging;
using Streetcode.BLL.MediatR.Media.Art.GetById;
using Streetcode.DAL.Repositories.Interfaces.Base;
using Xunit;
using ArtEntity = Streetcode.DAL.Entities.Media.Images.Art;

namespace Streetcode.XUnitTest.MediatR.Media.Art.GetById;

public class GetArtByIdHandlerTests
{
    private const int ArtId = 42;

    private readonly Mock<IRepositoryWrapper> _repositoryWrapperMock = new();
    private readonly Mock<IArtRepository> _artRepositoryMock = new();
    private readonly Mock<IMapper> _mapperMock = new();
    private readonly Mock<ILoggerService> _loggerMock = new();
    private readonly GetArtByIdHandler _handler;

    public GetArtByIdHandlerTests()
    {
        _repositoryWrapperMock
            .Setup(wrapper => wrapper.ArtRepository)
            .Returns(_artRepositoryMock.Object);

        _handler = new GetArtByIdHandler(
            _repositoryWrapperMock.Object,
            _mapperMock.Object,
            _loggerMock.Object);
    }

    [Fact]
    public async Task Handle_ArtExists_ReturnsOkWithMappedArt()
    {
        // Arrange
        var art = new ArtEntity { Id = ArtId, Title = "Title", Description = "Description", ImageId = 10 };
        var artDto = new ArtDTO { Id = ArtId, Title = "Title", Description = "Description", ImageId = 10 };

        SetupGetFirstOrDefaultAsync(art);
        _mapperMock
            .Setup(mapper => mapper.Map<ArtDTO>(art))
            .Returns(artDto);

        // Act
        var result = await _handler.Handle(new GetArtByIdQuery(ArtId), CancellationToken.None);

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Value.Should().BeSameAs(artDto);
        _loggerMock.Verify(
            logger => logger.LogError(It.IsAny<object>(), It.IsAny<string>()),
            Times.Never);
    }

    [Fact]
    public async Task Handle_ArtNotFound_ReturnsFailWithIdAndLogsError()
    {
        // Arrange
        var expectedError = $"Cannot find an art with corresponding id: {ArtId}";
        var query = new GetArtByIdQuery(ArtId);

        SetupGetFirstOrDefaultAsync(null);

        // Act
        var result = await _handler.Handle(query, CancellationToken.None);

        // Assert
        result.IsFailed.Should().BeTrue();
        result.Errors.Should().ContainSingle()
            .Which.Message.Should().Be(expectedError);
        _loggerMock.Verify(logger => logger.LogError(query, expectedError), Times.Once);
        _mapperMock.Verify(
            mapper => mapper.Map<ArtDTO>(It.IsAny<object>()),
            Times.Never);
    }

    [Fact]
    public async Task Handle_AnyRequest_SearchesArtByRequestId()
    {
        // Arrange
        Expression<Func<ArtEntity, bool>>? capturedPredicate = null;

        _artRepositoryMock
            .Setup(repository => repository.GetFirstOrDefaultAsync(
                It.IsAny<Expression<Func<ArtEntity, bool>>>(),
                It.IsAny<Func<IQueryable<ArtEntity>, IIncludableQueryable<ArtEntity, object>>>()))
            .Callback((
                Expression<Func<ArtEntity, bool>>? predicate,
                Func<IQueryable<ArtEntity>, IIncludableQueryable<ArtEntity, object>>? include) =>
                capturedPredicate = predicate)
            .ReturnsAsync((ArtEntity?)null);

        // Act
        await _handler.Handle(new GetArtByIdQuery(ArtId), CancellationToken.None);

        // Assert
        capturedPredicate.Should().NotBeNull();
        var matches = capturedPredicate!.Compile();
        matches(new ArtEntity { Id = ArtId }).Should().BeTrue();
        matches(new ArtEntity { Id = ArtId + 1 }).Should().BeFalse();
    }

    private void SetupGetFirstOrDefaultAsync(ArtEntity? art)
    {
        // Moq expressions cannot omit optional parameters (CS0854), so both are explicit.
        _artRepositoryMock
            .Setup(repository => repository.GetFirstOrDefaultAsync(
                It.IsAny<Expression<Func<ArtEntity, bool>>>(),
                It.IsAny<Func<IQueryable<ArtEntity>, IIncludableQueryable<ArtEntity, object>>>()))
            .ReturnsAsync(art);
    }
}
