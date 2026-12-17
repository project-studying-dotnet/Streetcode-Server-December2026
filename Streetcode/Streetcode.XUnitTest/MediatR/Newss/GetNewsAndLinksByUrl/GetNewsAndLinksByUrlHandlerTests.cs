using System.Linq.Expressions;
using AutoMapper;
using FluentAssertions;
using Microsoft.EntityFrameworkCore.Query;
using Moq;
using Streetcode.BLL.DTO.Media.Images;
using Streetcode.BLL.DTO.News;
using Streetcode.BLL.Interfaces.BlobStorage;
using Streetcode.BLL.Interfaces.Logging;
using Streetcode.BLL.MediatR.Newss.GetNewsAndLinksByUrl;
using Streetcode.DAL.Entities.News;
using Streetcode.DAL.Repositories.Interfaces.Base;
using Streetcode.DAL.Repositories.Interfaces.Newss;
using Xunit;

namespace Streetcode.XUnitTest.MediatR.Newss.GetNewsAndLinksByUrl;

public class GetNewsAndLinksByUrlHandlerTests
{
    private const string NewsUrl = "url-1";

    private readonly Mock<IRepositoryWrapper> _repositoryWrapperMock = new();
    private readonly Mock<INewsRepository> _newsRepositoryMock = new();
    private readonly Mock<IMapper> _mapperMock = new();
    private readonly Mock<IBlobService> _blobServiceMock = new();
    private readonly Mock<ILoggerService> _loggerMock = new();
    private readonly GetNewsAndLinksByUrlHandler _handler;

    private Expression<Func<News, bool>>? _capturedPredicate;
    private Func<IQueryable<News>, IIncludableQueryable<News, object>>? _capturedInclude;

    public GetNewsAndLinksByUrlHandlerTests()
    {
        _repositoryWrapperMock
            .Setup(wrapper => wrapper.NewsRepository)
            .Returns(_newsRepositoryMock.Object);

        _handler = new GetNewsAndLinksByUrlHandler(
            _mapperMock.Object,
            _repositoryWrapperMock.Object,
            _blobServiceMock.Object,
            _loggerMock.Object);
    }

    [Theory]
    [InlineData(1, 1, null, null)]
    [InlineData(3, 1, null, "url-2")]
    [InlineData(3, 2, "url-1", "url-3")]
    [InlineData(3, 3, "url-2", null)]
    public async Task Handle_NewsExists_ReturnsOkWithLinksToNeighbours(
        int newsCount, int currentId, string? expectedPrevUrl, string? expectedNextUrl)
    {
        // Arrange
        var newsDto = SetupNews(newsCount, currentId);

        // Act
        var result = await _handler.Handle(CreateQuery(currentId), CancellationToken.None);

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Value.News.Should().BeSameAs(newsDto);
        result.Value.PrevNewsUrl.Should().Be(expectedPrevUrl);
        result.Value.NextNewsUrl.Should().Be(expectedNextUrl);
        _loggerMock.Verify(
            logger => logger.LogError(It.IsAny<object>(), It.IsAny<string>()),
            Times.Never);
    }

    // With more than 3 news the suggested one is neither the current news nor its neighbour.
    // With 3 or fewer it is always the current news.
    [Theory]
    [InlineData(1, 1, 1)]
    [InlineData(3, 1, 1)]
    [InlineData(3, 3, 3)]
    [InlineData(4, 1, 4)]
    [InlineData(4, 2, 4)]
    [InlineData(4, 3, 1)]
    [InlineData(4, 4, 2)]
    [InlineData(6, 3, 6)]
    [InlineData(6, 5, 3)]
    public async Task Handle_NewsExists_ReturnsOkWithSuggestedNews(
        int newsCount, int currentId, int expectedSuggestedId)
    {
        // Arrange
        SetupNews(newsCount, currentId);

        // Act
        var result = await _handler.Handle(CreateQuery(currentId), CancellationToken.None);

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Value.RandomNews.Should().NotBeNull();
        result.Value.RandomNews!.RandomNewsUrl.Should().Be($"url-{expectedSuggestedId}");
        result.Value.RandomNews.Title.Should().Be($"Title {expectedSuggestedId}");
    }

    [Fact]
    public async Task Handle_NewsHasImage_ReturnsOkWithBase64FromBlobStorage()
    {
        // Arrange
        var newsDto = SetupNews(newsCount: 1, currentId: 1);
        newsDto.Image = new ImageDTO { Id = 10, BlobName = "photo.png" };
        _blobServiceMock
            .Setup(service => service.FindFileInStorageAsBase64("photo.png"))
            .Returns("photo-base64");

        // Act
        var result = await _handler.Handle(CreateQuery(1), CancellationToken.None);

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Value.News.Image!.Base64.Should().Be("photo-base64");
    }

    [Fact]
    public async Task Handle_NewsHasNoImage_ReturnsOkWithoutCallingBlobStorage()
    {
        // Arrange
        SetupNews(newsCount: 1, currentId: 1);

        // Act
        var result = await _handler.Handle(CreateQuery(1), CancellationToken.None);

        // Assert
        result.IsSuccess.Should().BeTrue();
        _blobServiceMock.Verify(
            service => service.FindFileInStorageAsBase64(It.IsAny<string>()),
            Times.Never);
    }

    [Fact]
    public async Task Handle_NewsNotFound_ReturnsFailWithUrlAndLogsError()
    {
        // Arrange
        var expectedError = $"No news by entered Url - {NewsUrl}";
        var query = new GetNewsAndLinksByUrlQuery(NewsUrl);

        SetupGetFirstOrDefaultAsync(null);

        // Act
        var result = await _handler.Handle(query, CancellationToken.None);

        // Assert
        result.IsFailed.Should().BeTrue();
        result.Errors.Should().ContainSingle()
            .Which.Message.Should().Be(expectedError);
        _loggerMock.Verify(logger => logger.LogError(query, expectedError), Times.Once);
    }

    [Fact]
    public async Task Handle_AnyRequest_SearchesNewsByRequestUrlWithInclude()
    {
        // Arrange
        SetupGetFirstOrDefaultAsync(null);

        // Act
        await _handler.Handle(new GetNewsAndLinksByUrlQuery(NewsUrl), CancellationToken.None);

        // Assert
        _capturedPredicate.Should().NotBeNull();
        var matches = _capturedPredicate!.Compile();
        matches(new News { URL = NewsUrl }).Should().BeTrue();
        matches(new News { URL = "another-url" }).Should().BeFalse();

        // Include() does nothing outside a real EF query, so only its presence is checked.
        _capturedInclude.Should().NotBeNull();
    }

    private static GetNewsAndLinksByUrlQuery CreateQuery(int newsId)
    {
        return new GetNewsAndLinksByUrlQuery($"url-{newsId}");
    }

    private NewsDTO SetupNews(int newsCount, int currentId)
    {
        var news = Enumerable.Range(1, newsCount)
            .Select(id => new News { Id = id, URL = $"url-{id}", Title = $"Title {id}" })
            .ToList();
        var currentNews = news.Single(item => item.Id == currentId);
        var currentNewsDto = new NewsDTO { Id = currentId, URL = currentNews.URL };

        SetupGetFirstOrDefaultAsync(currentNews);
        _newsRepositoryMock
            .Setup(repository => repository.GetAllAsync(
                It.IsAny<Expression<Func<News, bool>>>(),
                It.IsAny<Func<IQueryable<News>, IIncludableQueryable<News, object>>>()))
            .ReturnsAsync(news);
        _mapperMock
            .Setup(mapper => mapper.Map<NewsDTO>(currentNews))
            .Returns(currentNewsDto);

        return currentNewsDto;
    }

    private void SetupGetFirstOrDefaultAsync(News? news)
    {
        // Moq expressions cannot omit optional parameters (CS0854), so both are explicit.
        _newsRepositoryMock
            .Setup(repository => repository.GetFirstOrDefaultAsync(
                It.IsAny<Expression<Func<News, bool>>>(),
                It.IsAny<Func<IQueryable<News>, IIncludableQueryable<News, object>>>()))
            .Callback((
                Expression<Func<News, bool>>? predicate,
                Func<IQueryable<News>, IIncludableQueryable<News, object>>? include) =>
            {
                _capturedPredicate = predicate;
                _capturedInclude = include;
            })
            .ReturnsAsync(news);
    }
}
