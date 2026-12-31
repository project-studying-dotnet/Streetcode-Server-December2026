using Ardalis.Specification;
using AutoMapper;
using FluentAssertions;
using Moq;
using Repositories.Interfaces;
using Streetcode.BLL.DTO.Media.Images;
using Streetcode.BLL.Interfaces.BlobStorage;
using Streetcode.BLL.Interfaces.Logging;
using Streetcode.BLL.MediatR.Media.Image.GetById;
using Streetcode.DAL.Repositories.Interfaces.Base;
using Xunit;
using ImageEntity = Streetcode.DAL.Entities.Media.Images.Image;

namespace Streetcode.XUnitTest.MediatR.Media.Image.GetById;

public class GetImageByIdHandlerTests
{
    private const int ImageId = 7;

    private readonly Mock<IRepositoryWrapper> _repositoryWrapperMock = new();
    private readonly Mock<IImageRepository> _imageRepositoryMock = new();
    private readonly Mock<IMapper> _mapperMock = new();
    private readonly Mock<IBlobService> _blobServiceMock = new();
    private readonly Mock<ILoggerService> _loggerMock = new();
    private readonly GetImageByIdHandler _handler;

    public GetImageByIdHandlerTests()
    {
        _repositoryWrapperMock
            .Setup(wrapper => wrapper.ImageRepository)
            .Returns(_imageRepositoryMock.Object);

        _handler = new GetImageByIdHandler(
            _repositoryWrapperMock.Object,
            _mapperMock.Object,
            _blobServiceMock.Object,
            _loggerMock.Object);
    }

    [Fact]
    public async Task Handle_ImageExists_ReturnsOkWithBase64()
    {
        // Arrange
        var image = new ImageEntity { Id = ImageId, BlobName = "image.png" };

        SetupImages(new ImageEntity { Id = ImageId + 1 }, image);
        _mapperMock
            .Setup(mapper => mapper.Map<ImageDTO>(image))
            .Returns(new ImageDTO { Id = ImageId, BlobName = "image.png" });
        _blobServiceMock
            .Setup(service => service.FindFileInStorageAsBase64("image.png"))
            .Returns("base64");

        // Act
        var result = await _handler.Handle(new GetImageByIdQuery(ImageId), CancellationToken.None);

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Value.Id.Should().Be(ImageId);
        result.Value.Base64.Should().Be("base64");
    }

    [Fact]
    public async Task Handle_ImageNotFound_ReturnsFailAndLogsError()
    {
        // Arrange
        var expectedError = $"Cannot find a image with corresponding id: {ImageId}";
        var query = new GetImageByIdQuery(ImageId);

        SetupImages(new ImageEntity { Id = ImageId + 1 });

        // Act
        var result = await _handler.Handle(query, CancellationToken.None);

        // Assert
        result.IsFailed.Should().BeTrue();
        result.Errors.Should().ContainSingle()
            .Which.Message.Should().Be(expectedError);
        _loggerMock.Verify(logger => logger.LogError(query, expectedError), Times.Once);
    }

    private void SetupImages(params ImageEntity[] images)
    {
        _imageRepositoryMock
            .Setup(repository => repository.GetFirstOrDefaultBySpecAsync(It.IsAny<ISpecification<ImageEntity>>()))
            .ReturnsAsync((ISpecification<ImageEntity> specification) =>
                specification.Evaluate(images).FirstOrDefault());
    }
}
