using System.Linq.Expressions;
using AutoMapper;
using FluentAssertions;
using Microsoft.EntityFrameworkCore.Query;
using Moq;
using Streetcode.BLL.DTO.Media.Images;
using Streetcode.BLL.DTO.News;
using Streetcode.BLL.Interfaces.BlobStorage;
using Streetcode.BLL.Interfaces.Logging;
using Streetcode.BLL.MediatR.Newss.SortedByDateTime;
using Streetcode.DAL.Entities.News;
using Streetcode.DAL.Repositories.Interfaces.Base;
using Streetcode.DAL.Repositories.Interfaces.Newss;
using Xunit;

namespace Streetcode.XUnitTest.MediatR.Newss.SortedByDateTime;

public class SortedByDateTimeHandlerTests
{
    private readonly Mock<IRepositoryWrapper> _repositoryWrapperMock = new();
    private readonly Mock<INewsRepository> _newsRepositoryMock = new();
    private readonly Mock<IMapper> _mapperMock = new();
    private readonly Mock<IBlobService> _blobServiceMock = new();
    private readonly Mock<ILoggerService> _loggerMock = new();
    private readonly SortedByDateTimeHandler _handler;

    private Expression<Func<News, bool>>? _capturedPredicate;
    private Func<IQueryable<News>, IIncludableQueryable<News, object>>? _capturedInclude;

    public SortedByDateTimeHandlerTests()
    {
        _repositoryWrapperMock
            .Setup(wrapper => wrapper.NewsRepository)
            .Returns(_newsRepositoryMock.Object);

        _handler = new SortedByDateTimeHandler(
            _repositoryWrapperMock.Object,
            _mapperMock.Object,
            _blobServiceMock.Object,
            _loggerMock.Object);
    }

    [Fact]
    public async Task Handle_NewsAreUnordered_ReturnsOkWithNewestNewsFirst()
    {
        // Arrange
        var news = new List<News> { new() { Id = 1 }, new() { Id = 2 }, new() { Id = 3 } };
        var newsDtos = new List<NewsDTO>
        {
            new() { Id = 1, CreationDate = new DateTime(2026, 12, 2) },
            new() { Id = 2, CreationDate = new DateTime(2026, 12, 3) },
            new() { Id = 3, CreationDate = new DateTime(2026, 12, 1) },
        };

        SetupGetAllAsync(news);
        SetupMapper(news, newsDtos);

        // Act
        var result = await _handler.Handle(new SortedByDateTimeQuery(), CancellationToken.None);

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Value.Select(item => item.Id).Should().Equal(2, 1, 3);
        VerifyNothingLogged();
    }

    [Fact]
    public async Task Handle_NewsHaveImages_ReturnsOkWithBase64FromBlobStorage()
    {
        // Arrange
        var news = new List<News> { new() { Id = 1 }, new() { Id = 2 } };
        var newsDtos = new List<NewsDTO>
        {
            new() { Id = 1, Image = new ImageDTO { Id = 10, BlobName = "first.png" } },
            new() { Id = 2, Image = new ImageDTO { Id = 20, BlobName = "second.png" } },
        };

        SetupGetAllAsync(news);
        SetupMapper(news, newsDtos);
        _blobServiceMock
            .Setup(service => service.FindFileInStorageAsBase64("first.png"))
            .Returns("first-base64");
        _blobServiceMock
            .Setup(service => service.FindFileInStorageAsBase64("second.png"))
            .Returns("second-base64");

        // Act
        var result = await _handler.Handle(new SortedByDateTimeQuery(), CancellationToken.None);

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Value.Should().Equal(newsDtos);
        result.Value.Select(item => item.Image!.Base64).Should().Equal("first-base64", "second-base64");
        VerifyNothingLogged();
    }

    [Fact]
    public async Task Handle_NewsHasNoImage_ReturnsOkWithoutCallingBlobStorage()
    {
        // Arrange
        var news = new List<News> { new() { Id = 1 } };
        var newsDtos = new List<NewsDTO> { new() { Id = 1, Image = null } };

        SetupGetAllAsync(news);
        SetupMapper(news, newsDtos);

        // Act
        var result = await _handler.Handle(new SortedByDateTimeQuery(), CancellationToken.None);

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Value.Should().ContainSingle().Which.Image.Should().BeNull();
        VerifyBlobStorageNotCalled();
    }

    [Fact]
    public async Task Handle_NoNewsInDatabase_ReturnsOkWithEmptyCollection()
    {
        // Arrange
        var news = new List<News>();

        SetupGetAllAsync(news);
        SetupMapper(news, new List<NewsDTO>());

        // Act
        var result = await _handler.Handle(new SortedByDateTimeQuery(), CancellationToken.None);

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Value.Should().BeEmpty();
        VerifyNothingLogged();
    }

    [Fact]
    public async Task Handle_RepositoryReturnsNull_ReturnsFailAndLogsError()
    {
        // Arrange
        const string expectedError = "There are no news in the database";
        var query = new SortedByDateTimeQuery();

        SetupGetAllAsync(null);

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
    public async Task Handle_AnyRequest_LoadsAllNewsWithInclude()
    {
        // Arrange
        var news = new List<News>();

        SetupGetAllAsync(news);
        SetupMapper(news, new List<NewsDTO>());

        // Act
        await _handler.Handle(new SortedByDateTimeQuery(), CancellationToken.None);

        // Assert
        _capturedPredicate.Should().BeNull();

        // Include() does nothing outside a real EF query, so only its presence is checked.
        _capturedInclude.Should().NotBeNull();
    }

    private void SetupGetAllAsync(IEnumerable<News>? news)
    {
        // Moq expressions cannot omit optional parameters (CS0854), so both are explicit.
        _newsRepositoryMock
            .Setup(repository => repository.GetAllAsync(
                It.IsAny<Expression<Func<News, bool>>>(),
                It.IsAny<Func<IQueryable<News>, IIncludableQueryable<News, object>>>()))
            .Callback((
                Expression<Func<News, bool>>? predicate,
                Func<IQueryable<News>, IIncludableQueryable<News, object>>? include) =>
            {
                _capturedPredicate = predicate;
                _capturedInclude = include;
            })
            .ReturnsAsync(news!);
    }

    private void SetupMapper(IEnumerable<News> news, IEnumerable<NewsDTO> newsDtos)
    {
        _mapperMock
            .Setup(mapper => mapper.Map<IEnumerable<NewsDTO>>(news))
            .Returns(newsDtos);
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
