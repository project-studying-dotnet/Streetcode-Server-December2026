using System.Linq.Expressions;
using AutoMapper;
using FluentAssertions;
using Microsoft.EntityFrameworkCore.Query;
using Moq;
using Repositories.Interfaces;
using Streetcode.BLL.DTO.Media.Images;
using Streetcode.BLL.DTO.News;
using Streetcode.BLL.Interfaces.BlobStorage;
using Streetcode.BLL.Interfaces.Logging;
using Streetcode.BLL.MediatR.Newss.Update;
using Streetcode.DAL.Entities.Media.Images;
using Streetcode.DAL.Entities.News;
using Streetcode.DAL.Repositories.Interfaces.Base;
using Streetcode.DAL.Repositories.Interfaces.Newss;
using Xunit;

namespace Streetcode.XUnitTest.MediatR.Newss.Update;

public class UpdateNewsHandlerTests
{
    private const int ImageId = 10;

    private readonly Mock<IRepositoryWrapper> _repositoryWrapperMock = new();
    private readonly Mock<INewsRepository> _newsRepositoryMock = new();
    private readonly Mock<IImageRepository> _imageRepositoryMock = new();
    private readonly Mock<IMapper> _mapperMock = new();
    private readonly Mock<IBlobService> _blobServiceMock = new();
    private readonly Mock<ILoggerService> _loggerMock = new();
    private readonly UpdateNewsHandler _handler;

    private readonly UpdateNewsCommand _command = new(new NewsDTO { Id = 1, Title = "Title" });

    private Expression<Func<Image, bool>>? _capturedImagePredicate;

    public UpdateNewsHandlerTests()
    {
        _repositoryWrapperMock
            .Setup(wrapper => wrapper.NewsRepository)
            .Returns(_newsRepositoryMock.Object);
        _repositoryWrapperMock
            .Setup(wrapper => wrapper.ImageRepository)
            .Returns(_imageRepositoryMock.Object);

        _handler = new UpdateNewsHandler(
            _repositoryWrapperMock.Object,
            _mapperMock.Object,
            _blobServiceMock.Object,
            _loggerMock.Object);
    }

    [Fact]
    public async Task Handle_NewsHasImage_ReturnsOkWithBase64AndKeepsImage()
    {
        // Arrange
        var news = new News { Id = 1, Image = new Image { Id = ImageId, BlobName = "photo.png" } };
        var newsDto = new NewsDTO
        {
            Id = 1,
            Image = new ImageDTO { Id = ImageId, BlobName = "photo.png" },
        };

        SetupMapper(news, newsDto);
        SetupSaveChangesAsync(1);
        _blobServiceMock
            .Setup(service => service.FindFileInStorageAsBase64("photo.png"))
            .Returns("photo-base64");

        // Act
        var result = await _handler.Handle(_command, CancellationToken.None);

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Value.Should().BeSameAs(newsDto);
        result.Value.Image!.Base64.Should().Be("photo-base64");
        _newsRepositoryMock.Verify(repository => repository.Update(news), Times.Once);
        VerifyNoImageDeleted();
        _loggerMock.Verify(
            logger => logger.LogError(It.IsAny<object>(), It.IsAny<string>()),
            Times.Never);
    }

    [Fact]
    public async Task Handle_NewsHasNoImageAndStoredImageExists_ReturnsOkAndDeletesStoredImage()
    {
        // Arrange
        var news = new News { Id = 1, ImageId = ImageId, Image = null };
        var newsDto = new NewsDTO { Id = 1, ImageId = ImageId, Image = null };
        var storedImage = new Image { Id = ImageId };

        SetupMapper(news, newsDto);
        SetupGetImageAsync(storedImage);
        SetupSaveChangesAsync(1);

        // Act
        var result = await _handler.Handle(_command, CancellationToken.None);

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Value.Should().BeSameAs(newsDto);
        _imageRepositoryMock.Verify(repository => repository.Delete(storedImage), Times.Once);
        _newsRepositoryMock.Verify(repository => repository.Update(news), Times.Once);
        _blobServiceMock.Verify(
            service => service.FindFileInStorageAsBase64(It.IsAny<string>()),
            Times.Never);
    }

    [Fact]
    public async Task Handle_NewsHasNoImageAndStoredImageNotFound_ReturnsOkWithoutDeletingImage()
    {
        // Arrange
        var news = new News { Id = 1, Image = null };

        SetupMapper(news, new NewsDTO { Id = 1, Image = null });
        SetupGetImageAsync(null);
        SetupSaveChangesAsync(1);

        // Act
        var result = await _handler.Handle(_command, CancellationToken.None);

        // Assert
        result.IsSuccess.Should().BeTrue();
        _newsRepositoryMock.Verify(repository => repository.Update(news), Times.Once);
        VerifyNoImageDeleted();
    }

    [Fact]
    public async Task Handle_NewsHasNoImage_SearchesStoredImageByImageId()
    {
        // Arrange
        SetupMapper(new News { Image = null }, new NewsDTO { ImageId = ImageId, Image = null });
        SetupGetImageAsync(null);
        SetupSaveChangesAsync(1);

        // Act
        await _handler.Handle(_command, CancellationToken.None);

        // Assert
        _capturedImagePredicate.Should().NotBeNull();
        var matches = _capturedImagePredicate!.Compile();
        matches(new Image { Id = ImageId }).Should().BeTrue();
        matches(new Image { Id = ImageId + 1 }).Should().BeFalse();
    }

    [Fact]
    public async Task Handle_AnyRequest_SavesChangesAfterUpdatingNews()
    {
        // Arrange
        var calls = new List<string>();

        SetupMapper(new News(), new NewsDTO());
        _newsRepositoryMock
            .Setup(repository => repository.Update(It.IsAny<News>()))
            .Callback(() => calls.Add("update"));
        _repositoryWrapperMock
            .Setup(wrapper => wrapper.SaveChangesAsync())
            .Callback(() => calls.Add("save"))
            .ReturnsAsync(1);

        // Act
        await _handler.Handle(_command, CancellationToken.None);

        // Assert
        calls.Should().Equal("update", "save");
    }

    [Fact]
    public async Task Handle_MapperReturnsNull_ReturnsFailAndDoesNotUpdateNews()
    {
        // Arrange
        const string expectedError = "Cannot convert null to news";

        _mapperMock
            .Setup(mapper => mapper.Map<News>(_command.news))
            .Returns((News)null!);

        // Act
        var result = await _handler.Handle(_command, CancellationToken.None);

        // Assert
        result.IsFailed.Should().BeTrue();
        result.Errors.Should().ContainSingle()
            .Which.Message.Should().Be(expectedError);
        _loggerMock.Verify(logger => logger.LogError(_command, expectedError), Times.Once);
        _newsRepositoryMock.Verify(repository => repository.Update(It.IsAny<News>()), Times.Never);
        _repositoryWrapperMock.Verify(wrapper => wrapper.SaveChangesAsync(), Times.Never);
    }

    [Fact]
    public async Task Handle_NothingSaved_ReturnsFailAndLogsError()
    {
        // Arrange
        const string expectedError = "Failed to update news";

        SetupMapper(new News(), new NewsDTO());
        SetupSaveChangesAsync(0);

        // Act
        var result = await _handler.Handle(_command, CancellationToken.None);

        // Assert
        result.IsFailed.Should().BeTrue();
        result.Errors.Should().ContainSingle()
            .Which.Message.Should().Be(expectedError);
        _loggerMock.Verify(logger => logger.LogError(_command, expectedError), Times.Once);
    }

    private void SetupMapper(News news, NewsDTO newsDto)
    {
        _mapperMock
            .Setup(mapper => mapper.Map<News>(_command.news))
            .Returns(news);
        _mapperMock
            .Setup(mapper => mapper.Map<NewsDTO>(news))
            .Returns(newsDto);
    }

    private void SetupGetImageAsync(Image? image)
    {
        // Moq expressions cannot omit optional parameters (CS0854), so both are explicit.
        _imageRepositoryMock
            .Setup(repository => repository.GetFirstOrDefaultAsync(
                It.IsAny<Expression<Func<Image, bool>>>(),
                It.IsAny<Func<IQueryable<Image>, IIncludableQueryable<Image, object>>>()))
            .Callback((
                Expression<Func<Image, bool>>? predicate,
                Func<IQueryable<Image>, IIncludableQueryable<Image, object>>? include) =>
                _capturedImagePredicate = predicate)
            .ReturnsAsync(image);
    }

    private void SetupSaveChangesAsync(int savedRows)
    {
        _repositoryWrapperMock
            .Setup(wrapper => wrapper.SaveChangesAsync())
            .ReturnsAsync(savedRows);
    }

    private void VerifyNoImageDeleted()
    {
        _imageRepositoryMock.Verify(repository => repository.Delete(It.IsAny<Image>()), Times.Never);
    }
}
