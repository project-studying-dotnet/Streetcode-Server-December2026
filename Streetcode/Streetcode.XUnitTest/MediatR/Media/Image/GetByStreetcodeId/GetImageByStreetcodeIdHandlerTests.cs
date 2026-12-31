using Ardalis.Specification;
using AutoMapper;
using FluentAssertions;
using Moq;
using Repositories.Interfaces;
using Streetcode.BLL.DTO.Media.Images;
using Streetcode.BLL.Interfaces.BlobStorage;
using Streetcode.BLL.Interfaces.Logging;
using Streetcode.BLL.MediatR.Media.Image.GetByStreetcodeId;
using Streetcode.DAL.Entities.Media.Images;
using Streetcode.DAL.Entities.Streetcode;
using Streetcode.DAL.Repositories.Interfaces.Base;
using Xunit;
using ImageEntity = Streetcode.DAL.Entities.Media.Images.Image;

namespace Streetcode.XUnitTest.MediatR.Media.Image.GetByStreetcodeId;

public class GetImageByStreetcodeIdHandlerTests
{
    private const int StreetcodeId = 7;

    private readonly Mock<IRepositoryWrapper> _repositoryWrapperMock = new();
    private readonly Mock<IImageRepository> _imageRepositoryMock = new();
    private readonly Mock<IMapper> _mapperMock = new();
    private readonly Mock<IBlobService> _blobServiceMock = new();
    private readonly Mock<ILoggerService> _loggerMock = new();
    private readonly GetImageByStreetcodeIdHandler _handler;

    public GetImageByStreetcodeIdHandlerTests()
    {
        _repositoryWrapperMock
            .Setup(wrapper => wrapper.ImageRepository)
            .Returns(_imageRepositoryMock.Object);

        _handler = new GetImageByStreetcodeIdHandler(
            _repositoryWrapperMock.Object,
            _mapperMock.Object,
            _blobServiceMock.Object,
            _loggerMock.Object);
    }

    [Fact]
    public async Task Handle_ImagesExist_ReturnsImagesOfStreetcodeOrderedByAltWithBase64()
    {
        // Arrange
        SetupImages(
            CreateImage(1, StreetcodeId, "1"),
            CreateImage(2, StreetcodeId, "0"),
            CreateImage(3, StreetcodeId + 1, "0"));
        _mapperMock
            .Setup(mapper => mapper.Map<IEnumerable<ImageDTO>>(It.IsAny<IEnumerable<ImageEntity>>()))
            .Returns((object source) => ((IEnumerable<ImageEntity>)source)
                .Select(image => new ImageDTO { Id = image.Id, BlobName = image.BlobName })
                .ToList());
        _blobServiceMock
            .Setup(service => service.FindFileInStorageAsBase64(It.IsAny<string>()))
            .Returns((string name) => $"base64 of {name}");

        // Act
        var result = await _handler.Handle(new GetImageByStreetcodeIdQuery(StreetcodeId), CancellationToken.None);

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Value.Select(image => image.Id).Should().Equal(2, 1);
        result.Value.Select(image => image.Base64).Should().Equal("base64 of image-2.png", "base64 of image-1.png");
    }

    [Fact]
    public async Task Handle_StreetcodeHasNoImages_ReturnsFailAndLogsError()
    {
        // Arrange
        var expectedError = $"Cannot find an image with the corresponding streetcode id: {StreetcodeId}";
        var query = new GetImageByStreetcodeIdQuery(StreetcodeId);

        SetupImages(CreateImage(3, StreetcodeId + 1, "0"));

        // Act
        var result = await _handler.Handle(query, CancellationToken.None);

        // Assert
        result.IsFailed.Should().BeTrue();
        result.Errors.Should().ContainSingle()
            .Which.Message.Should().Be(expectedError);
        _loggerMock.Verify(logger => logger.LogError(query, expectedError), Times.Once);
    }

    private static ImageEntity CreateImage(int id, int streetcodeId, string alt)
    {
        return new ImageEntity
        {
            Id = id,
            BlobName = $"image-{id}.png",
            ImageDetails = new ImageDetails { Alt = alt },
            Streetcodes = new List<StreetcodeContent> { new() { Id = streetcodeId } },
        };
    }

    private void SetupImages(params ImageEntity[] images)
    {
        _imageRepositoryMock
            .Setup(repository => repository.GetAllBySpecAsync(It.IsAny<ISpecification<ImageEntity>>()))
            .ReturnsAsync((ISpecification<ImageEntity> specification) => specification.Evaluate(images));
    }
}
