using AutoMapper;
using FluentAssertions;
using Moq;
using Streetcode.BLL.DTO.News;
using Streetcode.BLL.Interfaces.Logging;
using Streetcode.BLL.MediatR.Newss.Create;
using Streetcode.DAL.Entities.News;
using Streetcode.DAL.Repositories.Interfaces.Base;
using Streetcode.DAL.Repositories.Interfaces.Newss;
using Xunit;

namespace Streetcode.XUnitTest.MediatR.Newss.Create;

public class CreateNewsHandlerTests
{
    private readonly Mock<IRepositoryWrapper> _repositoryWrapperMock = new();
    private readonly Mock<INewsRepository> _newsRepositoryMock = new();
    private readonly Mock<IMapper> _mapperMock = new();
    private readonly Mock<ILoggerService> _loggerMock = new();
    private readonly CreateNewsHandler _handler;

    private readonly CreateNewsCommand _command = new(new NewsDTO { Title = "Title", URL = "news-url" });

    public CreateNewsHandlerTests()
    {
        _repositoryWrapperMock
            .Setup(wrapper => wrapper.NewsRepository)
            .Returns(_newsRepositoryMock.Object);

        _handler = new CreateNewsHandler(
            _mapperMock.Object,
            _repositoryWrapperMock.Object,
            _loggerMock.Object);
    }

    [Fact]
    public async Task Handle_NewsSaved_ReturnsOkWithMappedCreatedNews()
    {
        // Arrange
        var news = new News { Title = "Title" };
        var createdNews = new News { Id = 5, Title = "Title" };
        var createdNewsDto = new NewsDTO { Id = 5, Title = "Title" };

        SetupMapperToEntity(news);
        SetupSaveChangesAsync(1);
        _newsRepositoryMock
            .Setup(repository => repository.Create(news))
            .Returns(createdNews);
        _mapperMock
            .Setup(mapper => mapper.Map<NewsDTO>(createdNews))
            .Returns(createdNewsDto);

        // Act
        var result = await _handler.Handle(_command, CancellationToken.None);

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Value.Should().BeSameAs(createdNewsDto);
        _loggerMock.Verify(
            logger => logger.LogError(It.IsAny<object>(), It.IsAny<string>()),
            Times.Never);
    }

    [Theory]
    [InlineData(0, null)]
    [InlineData(null, null)]
    [InlineData(7, 7)]
    public async Task Handle_AnyImageId_CreatesNewsWithNullInsteadOfZero(int? imageId, int? expectedImageId)
    {
        // Arrange
        News? capturedNews = null;

        SetupMapperToEntity(new News { ImageId = imageId });
        SetupSaveChangesAsync(1);
        _newsRepositoryMock
            .Setup(repository => repository.Create(It.IsAny<News>()))
            .Callback((News news) => capturedNews = new News { ImageId = news.ImageId });

        // Act
        await _handler.Handle(_command, CancellationToken.None);

        // Assert
        capturedNews.Should().NotBeNull();
        capturedNews!.ImageId.Should().Be(expectedImageId);
    }

    [Fact]
    public async Task Handle_AnyRequest_SavesChangesAfterCreatingNews()
    {
        // Arrange
        var calls = new List<string>();

        SetupMapperToEntity(new News());
        _newsRepositoryMock
            .Setup(repository => repository.Create(It.IsAny<News>()))
            .Callback(() => calls.Add("create"));
        _repositoryWrapperMock
            .Setup(wrapper => wrapper.SaveChangesAsync())
            .Callback(() => calls.Add("save"))
            .ReturnsAsync(1);

        // Act
        await _handler.Handle(_command, CancellationToken.None);

        // Assert
        calls.Should().Equal("create", "save");
    }

    [Fact]
    public async Task Handle_MapperReturnsNull_ReturnsFailAndDoesNotCreateNews()
    {
        // Arrange
        const string expectedError = "Cannot convert null to news";

        SetupMapperToEntity(null);

        // Act
        var result = await _handler.Handle(_command, CancellationToken.None);

        // Assert
        result.IsFailed.Should().BeTrue();
        result.Errors.Should().ContainSingle()
            .Which.Message.Should().Be(expectedError);
        _loggerMock.Verify(logger => logger.LogError(_command, expectedError), Times.Once);
        _newsRepositoryMock.Verify(repository => repository.Create(It.IsAny<News>()), Times.Never);
        _repositoryWrapperMock.Verify(wrapper => wrapper.SaveChangesAsync(), Times.Never);
    }

    [Fact]
    public async Task Handle_NothingSaved_ReturnsFailAndLogsError()
    {
        // Arrange
        const string expectedError = "Failed to create a news";

        SetupMapperToEntity(new News());
        SetupSaveChangesAsync(0);

        // Act
        var result = await _handler.Handle(_command, CancellationToken.None);

        // Assert
        result.IsFailed.Should().BeTrue();
        result.Errors.Should().ContainSingle()
            .Which.Message.Should().Be(expectedError);
        _loggerMock.Verify(logger => logger.LogError(_command, expectedError), Times.Once);
    }

    private void SetupMapperToEntity(News? news)
    {
        _mapperMock
            .Setup(mapper => mapper.Map<News>(_command.newNews))
            .Returns(news!);
    }

    private void SetupSaveChangesAsync(int savedRows)
    {
        _repositoryWrapperMock
            .Setup(wrapper => wrapper.SaveChangesAsync())
            .ReturnsAsync(savedRows);
    }
}
