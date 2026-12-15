using System.Linq.Expressions;
using AutoMapper;
using FluentAssertions;
using Microsoft.EntityFrameworkCore.Query;
using Moq;
using Repositories.Interfaces;
using Streetcode.BLL.DTO.Media.Art;
using Streetcode.BLL.Interfaces.Logging;
using Streetcode.BLL.MediatR.Media.Art.GetAll;
using Streetcode.DAL.Repositories.Interfaces.Base;
using Xunit;
using ArtEntity = Streetcode.DAL.Entities.Media.Images.Art;

namespace Streetcode.XUnitTest.MediatR.Media.Art.GetAll;

public class GetAllArtsHandlerTests
{
    private readonly Mock<IRepositoryWrapper> _repositoryWrapperMock = new();
    private readonly Mock<IArtRepository> _artRepositoryMock = new();
    private readonly Mock<IMapper> _mapperMock = new();
    private readonly Mock<ILoggerService> _loggerMock = new();
    private readonly GetAllArtsHandler _handler;

    public GetAllArtsHandlerTests()
    {
        _repositoryWrapperMock
            .Setup(wrapper => wrapper.ArtRepository)
            .Returns(_artRepositoryMock.Object);

        _handler = new GetAllArtsHandler(
            _repositoryWrapperMock.Object,
            _mapperMock.Object,
            _loggerMock.Object);
    }

    [Fact]
    public async Task Handle_ArtsExist_ReturnsOkWithMappedArts()
    {
        // Arrange
        var arts = new List<ArtEntity>
        {
            new() { Id = 1, Title = "First", Description = "First art", ImageId = 10 },
            new() { Id = 2, Title = "Second", Description = "Second art", ImageId = 20 },
        };
        var artDtos = new List<ArtDTO>
        {
            new() { Id = 1, Title = "First", Description = "First art", ImageId = 10 },
            new() { Id = 2, Title = "Second", Description = "Second art", ImageId = 20 },
        };

        SetupGetAllAsync(arts);
        SetupMapper(arts, artDtos);

        // Act
        var result = await _handler.Handle(new GetAllArtsQuery(), CancellationToken.None);

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Value.Should().BeSameAs(artDtos);
        VerifyNothingLogged();
    }

    [Fact]
    public async Task Handle_NoArtsInDatabase_ReturnsOkWithEmptyCollection()
    {
        // Arrange
        var arts = new List<ArtEntity>();

        SetupGetAllAsync(arts);
        SetupMapper(arts, new List<ArtDTO>());

        // Act
        var result = await _handler.Handle(new GetAllArtsQuery(), CancellationToken.None);

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Value.Should().BeEmpty();
        VerifyNothingLogged();
    }

    [Fact]
    public async Task Handle_RepositoryReturnsNull_ReturnsFailAndLogsError()
    {
        // Arrange
        const string expectedError = "Cannot find any arts";
        var query = new GetAllArtsQuery();

        SetupGetAllAsync(null);

        // Act
        var result = await _handler.Handle(query, CancellationToken.None);

        // Assert
        result.IsFailed.Should().BeTrue();
        result.Errors.Should().ContainSingle()
            .Which.Message.Should().Be(expectedError);
        _loggerMock.Verify(logger => logger.LogError(query, expectedError), Times.Once);
        _mapperMock.Verify(
            mapper => mapper.Map<IEnumerable<ArtDTO>>(It.IsAny<object>()),
            Times.Never);
    }

    [Fact]
    public async Task Handle_AnyRequest_RequestsAllArtsWithoutFilter()
    {
        // Arrange
        SetupGetAllAsync(new List<ArtEntity>());

        // Act
        await _handler.Handle(new GetAllArtsQuery(), CancellationToken.None);

        // Assert
        _artRepositoryMock.Verify(repository => repository.GetAllAsync(null, null), Times.Once);
    }

    private void SetupGetAllAsync(IEnumerable<ArtEntity>? arts)
    {
        // Moq expressions cannot omit optional parameters (CS0854), so both are explicit.
        _artRepositoryMock
            .Setup(repository => repository.GetAllAsync(
                It.IsAny<Expression<Func<ArtEntity, bool>>>(),
                It.IsAny<Func<IQueryable<ArtEntity>, IIncludableQueryable<ArtEntity, object>>>()))
            .ReturnsAsync(arts!);
    }

    private void SetupMapper(IEnumerable<ArtEntity> arts, IEnumerable<ArtDTO> artDtos)
    {
        _mapperMock
            .Setup(mapper => mapper.Map<IEnumerable<ArtDTO>>(arts))
            .Returns(artDtos);
    }

    private void VerifyNothingLogged()
    {
        _loggerMock.Verify(
            logger => logger.LogError(It.IsAny<object>(), It.IsAny<string>()),
            Times.Never);
    }
}
