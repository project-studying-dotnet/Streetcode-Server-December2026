using Ardalis.Specification;
using AutoMapper;
using FluentAssertions;
using Moq;
using Streetcode.BLL.DTO.Media.Images;
using Streetcode.BLL.DTO.News;
using Streetcode.BLL.Interfaces.BlobStorage;
using Streetcode.BLL.Interfaces.Logging;
using Streetcode.BLL.MediatR.Newss.GetByUrl;
using Streetcode.DAL.Entities.News;
using Streetcode.DAL.Repositories.Interfaces.Base;
using Streetcode.DAL.Repositories.Interfaces.Newss;
using Xunit;

namespace Streetcode.XUnitTest.MediatR.Newss.GetByUrl;

public class GetNewsByUrlHandlerTests
{
    private const string NewsUrl = "news-url";

    private readonly Mock<IRepositoryWrapper> _repositoryWrapperMock = new();
    private readonly Mock<INewsRepository> _newsRepositoryMock = new();
    private readonly Mock<IMapper> _mapperMock = new();
    private readonly Mock<IBlobService> _blobServiceMock = new();
    private readonly Mock<ILoggerService> _loggerMock = new();
    private readonly GetNewsByUrlHandler _handler;

    private ISpecification<News>? _capturedSpecification;

    public GetNewsByUrlHandlerTests()
    {
        _repositoryWrapperMock
            .Setup(wrapper => wrapper.NewsRepository)
            .Returns(_newsRepositoryMock.Object);

        _handler = new GetNewsByUrlHandler(
            _mapperMock.Object,
            _repositoryWrapperMock.Object,
            _blobServiceMock.Object,
            _loggerMock.Object);
    }

    [Fact]
    public async Task Handle_NewsHasImage_ReturnsOkWithBase64FromBlobStorage()
    {
        // Arrange
        var news = new News { URL = NewsUrl };
        var newsDto = new NewsDTO
        {
            URL = NewsUrl,
            Image = new ImageDTO { Id = 10, BlobName = "photo.png" },
        };

        SetupGetFirstOrDefaultAsync(news);
        SetupMapper(news, newsDto);
        _blobServiceMock
            .Setup(service => service.FindFileInStorageAsBase64("photo.png"))
            .Returns("photo-base64");

        // Act
        var result = await _handler.Handle(new GetNewsByUrlQuery(NewsUrl), CancellationToken.None);

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Value.Should().BeSameAs(newsDto);
        result.Value.Image!.Base64.Should().Be("photo-base64");
        _loggerMock.Verify(
            logger => logger.LogError(It.IsAny<object>(), It.IsAny<string>()),
            Times.Never);
    }

    [Fact]
    public async Task Handle_NewsHasNoImage_ReturnsOkWithoutCallingBlobStorage()
    {
        // Arrange
        var news = new News { URL = NewsUrl };
        var newsDto = new NewsDTO { URL = NewsUrl, Image = null };

        SetupGetFirstOrDefaultAsync(news);
        SetupMapper(news, newsDto);

        // Act
        var result = await _handler.Handle(new GetNewsByUrlQuery(NewsUrl), CancellationToken.None);

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Value.Should().BeSameAs(newsDto);
        VerifyBlobStorageNotCalled();
    }

    [Fact]
    public async Task Handle_NewsNotFound_ReturnsFailWithUrlAndLogsError()
    {
        // Arrange
        var expectedError = $"No news by entered Url - {NewsUrl}";
        var query = new GetNewsByUrlQuery(NewsUrl);

        SetupGetFirstOrDefaultAsync(null);

        // Act
        var result = await _handler.Handle(query, CancellationToken.None);

        // Assert
        result.IsFailed.Should().BeTrue();
        result.Errors.Should().ContainSingle()
            .Which.Message.Should().Be(expectedError);
        _loggerMock.Verify(logger => logger.LogError(query, expectedError), Times.Once);
        VerifyBlobStorageNotCalled();
    }

    [Fact]
    public async Task Handle_AnyRequest_SearchesNewsByRequestUrlWithInclude()
    {
        // Arrange
        SetupGetFirstOrDefaultAsync(null);

        // Act
        await _handler.Handle(new GetNewsByUrlQuery(NewsUrl), CancellationToken.None);

        // Assert
        _capturedSpecification.Should().NotBeNull();
        _capturedSpecification!.IsSatisfiedBy(new News { URL = NewsUrl }).Should().BeTrue();
        _capturedSpecification.IsSatisfiedBy(new News { URL = "another-url" }).Should().BeFalse();
        _capturedSpecification.IncludeExpressions.Should().ContainSingle();
    }

    private void SetupGetFirstOrDefaultAsync(News? news)
    {
        _newsRepositoryMock
            .Setup(repository => repository.GetFirstOrDefaultBySpecAsync(It.IsAny<ISpecification<News>>()))
            .Callback((ISpecification<News> specification) => _capturedSpecification = specification)
            .ReturnsAsync(news);
    }

    private void SetupMapper(News news, NewsDTO newsDto)
    {
        _mapperMock
            .Setup(mapper => mapper.Map<NewsDTO>(news))
            .Returns(newsDto);
    }

    private void VerifyBlobStorageNotCalled()
    {
        _blobServiceMock.Verify(
            service => service.FindFileInStorageAsBase64(It.IsAny<string>()),
            Times.Never);
    }
}
