using System.Linq.Expressions;
using AutoMapper;
using FluentAssertions;
using Microsoft.EntityFrameworkCore.Query;
using Moq;
using Repositories.Interfaces;
using Streetcode.BLL.DTO.Media.Art;
using Streetcode.BLL.DTO.Media.Images;
using Streetcode.BLL.Interfaces.BlobStorage;
using Streetcode.BLL.Interfaces.Logging;
using Streetcode.BLL.MediatR.Media.Art.GetByStreetcodeId;
using Streetcode.DAL.Entities.Streetcode;
using Streetcode.DAL.Repositories.Interfaces.Base;
using Xunit;
using ArtEntity = Streetcode.DAL.Entities.Media.Images.Art;

namespace Streetcode.XUnitTest.MediatR.Media.Art.GetByStreetcodeId;

public class GetArtsByStreetcodeIdHandlerTests
{
    private const int StreetcodeId = 7;

    private readonly Mock<IRepositoryWrapper> _repositoryWrapperMock = new();
    private readonly Mock<IArtRepository> _artRepositoryMock = new();
    private readonly Mock<IMapper> _mapperMock = new();
    private readonly Mock<IBlobService> _blobServiceMock = new();
    private readonly Mock<ILoggerService> _loggerMock = new();
    private readonly GetArtsByStreetcodeIdHandler _handler;

    public GetArtsByStreetcodeIdHandlerTests()
    {
        _repositoryWrapperMock
            .Setup(wrapper => wrapper.ArtRepository)
            .Returns(_artRepositoryMock.Object);

        _handler = new GetArtsByStreetcodeIdHandler(
            _repositoryWrapperMock.Object,
            _mapperMock.Object,
            _blobServiceMock.Object,
            _loggerMock.Object);
    }

    [Fact]
    public async Task Handle_ArtsHaveImages_ReturnsOkWithBase64FromBlobStorage()
    {
        // Arrange
        var arts = new List<ArtEntity> { new() { Id = 1 }, new() { Id = 2 } };
        var artDtos = new List<ArtDTO>
        {
            new() { Id = 1, Image = new ImageDTO { Id = 10, BlobName = "first.png" } },
            new() { Id = 2, Image = new ImageDTO { Id = 20, BlobName = "second.png" } },
        };

        SetupGetAllAsync(arts);
        SetupMapper(arts, artDtos);
        _blobServiceMock
            .Setup(service => service.FindFileInStorageAsBase64("first.png"))
            .Returns("first-base64");
        _blobServiceMock
            .Setup(service => service.FindFileInStorageAsBase64("second.png"))
            .Returns("second-base64");

        // Act
        var result = await _handler.Handle(new GetArtsByStreetcodeIdQuery(StreetcodeId), CancellationToken.None);

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Value.Should().BeSameAs(artDtos);
        result.Value.Select(art => art.Image!.Base64).Should().Equal("first-base64", "second-base64");
        VerifyNothingLogged();
    }

    [Fact]
    public async Task Handle_ArtHasNoImage_ReturnsOkWithoutCallingBlobStorage()
    {
        // Arrange
        var arts = new List<ArtEntity> { new() { Id = 1 } };
        var artDtos = new List<ArtDTO> { new() { Id = 1, Image = null } };

        SetupGetAllAsync(arts);
        SetupMapper(arts, artDtos);

        // Act
        var result = await _handler.Handle(new GetArtsByStreetcodeIdQuery(StreetcodeId), CancellationToken.None);

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Value.Should().ContainSingle().Which.Image.Should().BeNull();
        VerifyBlobStorageNotCalled();
    }

    [Fact]
    public async Task Handle_ImageHasNoBlobName_ReturnsOkWithoutCallingBlobStorage()
    {
        // Arrange
        var arts = new List<ArtEntity> { new() { Id = 1 } };
        var artDtos = new List<ArtDTO>
        {
            new() { Id = 1, Image = new ImageDTO { Id = 10, BlobName = null } },
        };

        SetupGetAllAsync(arts);
        SetupMapper(arts, artDtos);

        // Act
        var result = await _handler.Handle(new GetArtsByStreetcodeIdQuery(StreetcodeId), CancellationToken.None);

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Value.Should().ContainSingle().Which.Image!.Base64.Should().BeNull();
        VerifyBlobStorageNotCalled();
    }

    [Fact]
    public async Task Handle_StreetcodeHasNoArts_ReturnsOkWithEmptyCollection()
    {
        // Arrange
        var arts = new List<ArtEntity>();

        SetupGetAllAsync(arts);
        SetupMapper(arts, new List<ArtDTO>());

        // Act
        var result = await _handler.Handle(new GetArtsByStreetcodeIdQuery(StreetcodeId), CancellationToken.None);

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Value.Should().BeEmpty();
        VerifyBlobStorageNotCalled();
        VerifyNothingLogged();
    }

    [Fact]
    public async Task Handle_RepositoryReturnsNull_ReturnsFailWithIdAndLogsError()
    {
        // Arrange
        var expectedError = $"Cannot find any art with corresponding streetcode id: {StreetcodeId}";
        var query = new GetArtsByStreetcodeIdQuery(StreetcodeId);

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
        VerifyBlobStorageNotCalled();
    }

    [Fact]
    public async Task Handle_AnyRequest_SearchesArtsByRequestStreetcodeIdWithInclude()
    {
        // Arrange
        Expression<Func<ArtEntity, bool>>? capturedPredicate = null;
        Func<IQueryable<ArtEntity>, IIncludableQueryable<ArtEntity, object>>? capturedInclude = null;

        _artRepositoryMock
            .Setup(repository => repository.GetAllAsync(
                It.IsAny<Expression<Func<ArtEntity, bool>>>(),
                It.IsAny<Func<IQueryable<ArtEntity>, IIncludableQueryable<ArtEntity, object>>>()))
            .Callback((
                Expression<Func<ArtEntity, bool>>? predicate,
                Func<IQueryable<ArtEntity>, IIncludableQueryable<ArtEntity, object>>? include) =>
            {
                capturedPredicate = predicate;
                capturedInclude = include;
            })
            .ReturnsAsync(new List<ArtEntity>());

        // Act
        await _handler.Handle(new GetArtsByStreetcodeIdQuery(StreetcodeId), CancellationToken.None);

        // Assert
        capturedPredicate.Should().NotBeNull();
        var matches = capturedPredicate!.Compile();
        matches(CreateArtLinkedTo(StreetcodeId)).Should().BeTrue();
        matches(CreateArtLinkedTo(StreetcodeId + 1, StreetcodeId)).Should().BeTrue();
        matches(CreateArtLinkedTo(StreetcodeId + 1)).Should().BeFalse();
        matches(CreateArtLinkedTo()).Should().BeFalse();

        // Include() does nothing outside a real EF query, so only its presence is checked.
        capturedInclude.Should().NotBeNull();
    }

    private static ArtEntity CreateArtLinkedTo(params int[] streetcodeIds)
    {
        return new ArtEntity
        {
            StreetcodeArts = streetcodeIds
                .Select(id => new StreetcodeArt { StreetcodeId = id })
                .ToList(),
        };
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

    private void VerifyBlobStorageNotCalled()
    {
        _blobServiceMock.Verify(
            service => service.FindFileInStorageAsBase64(It.IsAny<string>()),
            Times.Never);
    }

    private void VerifyNothingLogged()
    {
        _loggerMock.Verify(
            logger => logger.LogError(It.IsAny<object>(), It.IsAny<string>()),
            Times.Never);
    }
}
