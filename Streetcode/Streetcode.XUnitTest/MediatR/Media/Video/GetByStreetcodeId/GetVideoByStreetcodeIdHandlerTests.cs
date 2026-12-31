using System.Linq.Expressions;
using Ardalis.Specification;
using AutoMapper;
using FluentAssertions;
using Microsoft.EntityFrameworkCore.Query;
using Moq;
using Repositories.Interfaces;
using Streetcode.BLL.DTO.Media.Video;
using Streetcode.BLL.Interfaces.Logging;
using Streetcode.BLL.MediatR.Media.Video.GetByStreetcodeId;
using Streetcode.BLL.MediatR.ResultVariations;
using Streetcode.DAL.Entities.Streetcode;
using Streetcode.DAL.Repositories.Interfaces.Base;
using Streetcode.DAL.Repositories.Interfaces.Streetcode;
using Xunit;
using VideoEntity = Streetcode.DAL.Entities.Media.Video;

namespace Streetcode.XUnitTest.MediatR.Media.Video.GetByStreetcodeId;

public class GetVideoByStreetcodeIdHandlerTests
{
    private const int StreetcodeId = 7;

    private readonly Mock<IRepositoryWrapper> _repositoryWrapperMock = new();
    private readonly Mock<IVideoRepository> _videoRepositoryMock = new();
    private readonly Mock<IStreetcodeRepository> _streetcodeRepositoryMock = new();
    private readonly Mock<IMapper> _mapperMock = new();
    private readonly Mock<ILoggerService> _loggerMock = new();
    private readonly GetVideoByStreetcodeIdHandler _handler;

    public GetVideoByStreetcodeIdHandlerTests()
    {
        _repositoryWrapperMock
            .Setup(wrapper => wrapper.VideoRepository)
            .Returns(_videoRepositoryMock.Object);
        _repositoryWrapperMock
            .Setup(wrapper => wrapper.StreetcodeRepository)
            .Returns(_streetcodeRepositoryMock.Object);

        _handler = new GetVideoByStreetcodeIdHandler(
            _repositoryWrapperMock.Object,
            _mapperMock.Object,
            _loggerMock.Object);
    }

    [Fact]
    public async Task Handle_VideoExists_ReturnsOkWithoutCheckingStreetcode()
    {
        // Arrange
        var video = new VideoEntity { Id = 1, StreetcodeId = StreetcodeId };
        var videoDto = new VideoDTO { Id = 1, StreetcodeId = StreetcodeId };

        SetupVideoRepository(video);
        _mapperMock
            .Setup(mapper => mapper.Map<VideoDTO>(video))
            .Returns(videoDto);

        // Act
        var result = await _handler.Handle(new GetVideoByStreetcodeIdQuery(StreetcodeId), CancellationToken.None);

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Value.Should().BeSameAs(videoDto);
        _streetcodeRepositoryMock.Verify(
            repository => repository.AnyBySpecAsync(It.IsAny<ISpecification<StreetcodeContent>>()),
            Times.Never);
    }

    [Fact]
    public async Task Handle_VideoNotFoundButStreetcodeExists_ReturnsNullResult()
    {
        // Arrange
        SetupVideoRepository(null);
        SetupStreetcodeRepository(true);

        // Act
        var result = await _handler.Handle(new GetVideoByStreetcodeIdQuery(StreetcodeId), CancellationToken.None);

        // Assert
        result.Should().BeOfType<NullResult<VideoDTO>>();
        result.IsSuccess.Should().BeTrue();
        result.Value.Should().BeNull();
        _loggerMock.Verify(
            logger => logger.LogError(It.IsAny<object>(), It.IsAny<string>()),
            Times.Never);
    }

    [Fact]
    public async Task Handle_VideoAndStreetcodeNotFound_ReturnsFailAndLogsError()
    {
        // Arrange
        var expectedError = $"Streetcode with id: {StreetcodeId} doesn`t exist";
        var query = new GetVideoByStreetcodeIdQuery(StreetcodeId);

        SetupVideoRepository(null);
        SetupStreetcodeRepository(false);

        // Act
        var result = await _handler.Handle(query, CancellationToken.None);

        // Assert
        result.IsFailed.Should().BeTrue();
        result.Errors.Should().ContainSingle()
            .Which.Message.Should().Be(expectedError);
        _loggerMock.Verify(logger => logger.LogError(query, expectedError), Times.Once);
    }

    [Fact]
    public async Task Handle_AnyRequest_SearchesVideoAndStreetcodeByRequestStreetcodeId()
    {
        // Arrange
        Expression<Func<VideoEntity, bool>>? videoPredicate = null;
        ISpecification<StreetcodeContent>? streetcodeSpecification = null;

        _videoRepositoryMock
            .Setup(repository => repository.GetFirstOrDefaultAsync(
                It.IsAny<Expression<Func<VideoEntity, bool>>>(),
                It.IsAny<Func<IQueryable<VideoEntity>, IIncludableQueryable<VideoEntity, object>>>()))
            .Callback((
                Expression<Func<VideoEntity, bool>>? predicate,
                Func<IQueryable<VideoEntity>, IIncludableQueryable<VideoEntity, object>>? _) =>
                videoPredicate = predicate)
            .ReturnsAsync((VideoEntity?)null);
        _streetcodeRepositoryMock
            .Setup(repository => repository.AnyBySpecAsync(It.IsAny<ISpecification<StreetcodeContent>>()))
            .Callback((ISpecification<StreetcodeContent> specification) => streetcodeSpecification = specification)
            .ReturnsAsync(true);

        // Act
        await _handler.Handle(new GetVideoByStreetcodeIdQuery(StreetcodeId), CancellationToken.None);

        // Assert
        videoPredicate.Should().NotBeNull();
        var videoMatches = videoPredicate!.Compile();
        videoMatches(new VideoEntity { StreetcodeId = StreetcodeId }).Should().BeTrue();
        videoMatches(new VideoEntity { StreetcodeId = StreetcodeId + 1 }).Should().BeFalse();

        streetcodeSpecification.Should().NotBeNull();
        streetcodeSpecification!.IsSatisfiedBy(new StreetcodeContent { Id = StreetcodeId }).Should().BeTrue();
        streetcodeSpecification.IsSatisfiedBy(new StreetcodeContent { Id = StreetcodeId + 1 }).Should().BeFalse();
    }

    private void SetupVideoRepository(VideoEntity? video)
    {
        _videoRepositoryMock
            .Setup(repository => repository.GetFirstOrDefaultAsync(
                It.IsAny<Expression<Func<VideoEntity, bool>>>(),
                It.IsAny<Func<IQueryable<VideoEntity>, IIncludableQueryable<VideoEntity, object>>>()))
            .ReturnsAsync(video);
    }

    private void SetupStreetcodeRepository(bool exists)
    {
        _streetcodeRepositoryMock
            .Setup(repository => repository.AnyBySpecAsync(It.IsAny<ISpecification<StreetcodeContent>>()))
            .ReturnsAsync(exists);
    }
}
