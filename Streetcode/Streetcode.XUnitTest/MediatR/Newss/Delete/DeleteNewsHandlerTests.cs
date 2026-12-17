using System.Linq.Expressions;
using FluentAssertions;
using Microsoft.EntityFrameworkCore.Query;
using Moq;
using Repositories.Interfaces;
using Streetcode.BLL.Interfaces.Logging;
using Streetcode.BLL.MediatR.Newss.Delete;
using Streetcode.DAL.Entities.Media.Images;
using Streetcode.DAL.Entities.News;
using Streetcode.DAL.Repositories.Interfaces.Base;
using Streetcode.DAL.Repositories.Interfaces.Newss;
using Xunit;

namespace Streetcode.XUnitTest.MediatR.Newss.Delete;

public class DeleteNewsHandlerTests
{
    private const int NewsId = 42;

    private readonly Mock<IRepositoryWrapper> _repositoryWrapperMock = new();
    private readonly Mock<INewsRepository> _newsRepositoryMock = new();
    private readonly Mock<IImageRepository> _imageRepositoryMock = new();
    private readonly Mock<ILoggerService> _loggerMock = new();
    private readonly DeleteNewsHandler _handler;

    private readonly DeleteNewsCommand _command = new(NewsId);

    private Expression<Func<News, bool>>? _capturedPredicate;

    public DeleteNewsHandlerTests()
    {
        _repositoryWrapperMock
            .Setup(wrapper => wrapper.NewsRepository)
            .Returns(_newsRepositoryMock.Object);
        _repositoryWrapperMock
            .Setup(wrapper => wrapper.ImageRepository)
            .Returns(_imageRepositoryMock.Object);

        _handler = new DeleteNewsHandler(_repositoryWrapperMock.Object, _loggerMock.Object);
    }

    [Fact]
    public async Task Handle_NewsHasNoImage_ReturnsOkAndDeletesOnlyNews()
    {
        // Arrange
        var news = new News { Id = NewsId, Image = null };

        SetupGetFirstOrDefaultAsync(news);
        SetupSaveChangesAsync(1);

        // Act
        var result = await _handler.Handle(_command, CancellationToken.None);

        // Assert
        result.IsSuccess.Should().BeTrue();
        _newsRepositoryMock.Verify(repository => repository.Delete(news), Times.Once);
        _imageRepositoryMock.Verify(repository => repository.Delete(It.IsAny<Image>()), Times.Never);
        _loggerMock.Verify(
            logger => logger.LogError(It.IsAny<object>(), It.IsAny<string>()),
            Times.Never);
    }

    [Fact]
    public async Task Handle_NewsHasImage_ReturnsOkAndDeletesNewsWithImage()
    {
        // Arrange
        var image = new Image { Id = 10 };
        var news = new News { Id = NewsId, Image = image };

        SetupGetFirstOrDefaultAsync(news);
        SetupSaveChangesAsync(2);

        // Act
        var result = await _handler.Handle(_command, CancellationToken.None);

        // Assert
        result.IsSuccess.Should().BeTrue();
        _newsRepositoryMock.Verify(repository => repository.Delete(news), Times.Once);
        _imageRepositoryMock.Verify(repository => repository.Delete(image), Times.Once);
    }

    [Fact]
    public async Task Handle_NewsExists_SavesChangesOnceAfterDeleting()
    {
        // Arrange
        var calls = new List<string>();

        SetupGetFirstOrDefaultAsync(new News { Id = NewsId, Image = new Image() });
        _imageRepositoryMock
            .Setup(repository => repository.Delete(It.IsAny<Image>()))
            .Callback(() => calls.Add("delete"));
        _newsRepositoryMock
            .Setup(repository => repository.Delete(It.IsAny<News>()))
            .Callback(() => calls.Add("delete"));
        _repositoryWrapperMock
            .Setup(wrapper => wrapper.SaveChangesAsync())
            .Callback(() => calls.Add("save"))
            .ReturnsAsync(2);

        // Act
        await _handler.Handle(_command, CancellationToken.None);

        // Assert
        calls.Should().Equal("delete", "delete", "save");
    }

    [Fact]
    public async Task Handle_NewsNotFound_ReturnsFailWithIdAndDeletesNothing()
    {
        // Arrange
        var expectedError = $"No news found by entered Id - {NewsId}";

        SetupGetFirstOrDefaultAsync(null);

        // Act
        var result = await _handler.Handle(_command, CancellationToken.None);

        // Assert
        result.IsFailed.Should().BeTrue();
        result.Errors.Should().ContainSingle()
            .Which.Message.Should().Be(expectedError);
        _loggerMock.Verify(logger => logger.LogError(_command, expectedError), Times.Once);
        _newsRepositoryMock.Verify(repository => repository.Delete(It.IsAny<News>()), Times.Never);
        _repositoryWrapperMock.Verify(wrapper => wrapper.SaveChangesAsync(), Times.Never);
    }

    [Fact]
    public async Task Handle_NothingSaved_ReturnsFailAndLogsError()
    {
        // Arrange
        const string expectedError = "Failed to delete news";

        SetupGetFirstOrDefaultAsync(new News { Id = NewsId });
        SetupSaveChangesAsync(0);

        // Act
        var result = await _handler.Handle(_command, CancellationToken.None);

        // Assert
        result.IsFailed.Should().BeTrue();
        result.Errors.Should().ContainSingle()
            .Which.Message.Should().Be(expectedError);
        _loggerMock.Verify(logger => logger.LogError(_command, expectedError), Times.Once);
    }

    [Fact]
    public async Task Handle_AnyRequest_SearchesNewsByRequestId()
    {
        // Arrange
        SetupGetFirstOrDefaultAsync(null);

        // Act
        await _handler.Handle(_command, CancellationToken.None);

        // Assert
        _capturedPredicate.Should().NotBeNull();
        var matches = _capturedPredicate!.Compile();
        matches(new News { Id = NewsId }).Should().BeTrue();
        matches(new News { Id = NewsId + 1 }).Should().BeFalse();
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
                _capturedPredicate = predicate)
            .ReturnsAsync(news);
    }

    private void SetupSaveChangesAsync(int savedRows)
    {
        _repositoryWrapperMock
            .Setup(wrapper => wrapper.SaveChangesAsync())
            .ReturnsAsync(savedRows);
    }
}
