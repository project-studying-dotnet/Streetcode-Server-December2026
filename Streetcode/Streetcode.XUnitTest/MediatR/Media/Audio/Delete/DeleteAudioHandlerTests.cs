using System.Linq.Expressions;
using FluentAssertions;
using MediatR;
using Microsoft.EntityFrameworkCore.Query;
using Moq;
using Repositories.Interfaces;
using Streetcode.BLL.Interfaces.BlobStorage;
using Streetcode.BLL.Interfaces.Logging;
using Streetcode.BLL.MediatR.Media.Audio.Delete;
using Streetcode.DAL.Repositories.Interfaces.Base;
using Xunit;
using AudioEntity = Streetcode.DAL.Entities.Media.Audio;

namespace Streetcode.XUnitTest.MediatR.Media.Audio.Delete;

public class DeleteAudioHandlerTests
{
    private const int AudioId = 3;
    private const string BlobName = "blob-name.mp3";

    private readonly Mock<IRepositoryWrapper> _repositoryWrapperMock = new();
    private readonly Mock<IAudioRepository> _audioRepositoryMock = new();
    private readonly Mock<IBlobService> _blobServiceMock = new();
    private readonly Mock<ILoggerService> _loggerMock = new();
    private readonly DeleteAudioHandler _handler;

    public DeleteAudioHandlerTests()
    {
        _repositoryWrapperMock
            .Setup(wrapper => wrapper.AudioRepository)
            .Returns(_audioRepositoryMock.Object);

        _handler = new DeleteAudioHandler(
            _repositoryWrapperMock.Object,
            _blobServiceMock.Object,
            _loggerMock.Object);
    }

    [Fact]
    public async Task Handle_AudioExistsAndDeleted_ReturnsOkDeletesFileAndLogsInformation()
    {
        var audio = new AudioEntity { Id = AudioId, BlobName = BlobName };

        SetupGetFirstOrDefaultAsync(audio);
        SetupSaveChanges(1);

        var result = await _handler.Handle(new DeleteAudioCommand(AudioId), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        result.Value.Should().Be(Unit.Value);
        _audioRepositoryMock.Verify(repository => repository.Delete(audio), Times.Once);
        _blobServiceMock.Verify(service => service.DeleteFileInStorage(BlobName), Times.Once);
        _loggerMock.Verify(logger => logger.LogInformation(It.IsAny<string>()), Times.Once);
        _loggerMock.Verify(
            logger => logger.LogError(It.IsAny<object>(), It.IsAny<string>()),
            Times.Never);
    }

    [Fact]
    public async Task Handle_AudioNotFound_ReturnsFailWithIdAndLogsError()
    {
        var expectedError = $"Cannot find an audio with corresponding categoryId: {AudioId}";
        var command = new DeleteAudioCommand(AudioId);

        SetupGetFirstOrDefaultAsync(null);

        var result = await _handler.Handle(command, CancellationToken.None);

        result.IsFailed.Should().BeTrue();
        result.Errors.Should().ContainSingle()
            .Which.Message.Should().Be(expectedError);
        _loggerMock.Verify(logger => logger.LogError(command, expectedError), Times.Once);
        _audioRepositoryMock.Verify(repository => repository.Delete(It.IsAny<AudioEntity>()), Times.Never);
        _blobServiceMock.Verify(service => service.DeleteFileInStorage(It.IsAny<string>()), Times.Never);
    }

    [Fact]
    public async Task Handle_NothingDeletedFromDatabase_ReturnsFailKeepsFileAndLogsError()
    {
        const string expectedError = "Failed to delete an audio";
        var command = new DeleteAudioCommand(AudioId);

        SetupGetFirstOrDefaultAsync(new AudioEntity { Id = AudioId, BlobName = BlobName });
        SetupSaveChanges(0);

        var result = await _handler.Handle(command, CancellationToken.None);

        result.IsFailed.Should().BeTrue();
        result.Errors.Should().ContainSingle()
            .Which.Message.Should().Be(expectedError);
        _loggerMock.Verify(logger => logger.LogError(command, expectedError), Times.Once);
        _blobServiceMock.Verify(service => service.DeleteFileInStorage(It.IsAny<string>()), Times.Never);
        _loggerMock.Verify(logger => logger.LogInformation(It.IsAny<string>()), Times.Never);
    }

    [Fact]
    public async Task Handle_AnyRequest_SearchesAudioByRequestId()
    {
        Expression<Func<AudioEntity, bool>>? capturedPredicate = null;

        _audioRepositoryMock
            .Setup(repository => repository.GetFirstOrDefaultAsync(
                It.IsAny<Expression<Func<AudioEntity, bool>>>(),
                It.IsAny<Func<IQueryable<AudioEntity>, IIncludableQueryable<AudioEntity, object>>>()))
            .Callback((
                Expression<Func<AudioEntity, bool>>? predicate,
                Func<IQueryable<AudioEntity>, IIncludableQueryable<AudioEntity, object>>? include) =>
                capturedPredicate = predicate)
            .ReturnsAsync((AudioEntity?)null);

        await _handler.Handle(new DeleteAudioCommand(AudioId), CancellationToken.None);

        capturedPredicate.Should().NotBeNull();
        var matches = capturedPredicate!.Compile();
        matches(new AudioEntity { Id = AudioId }).Should().BeTrue();
        matches(new AudioEntity { Id = AudioId + 1 }).Should().BeFalse();
    }

    private void SetupGetFirstOrDefaultAsync(AudioEntity? audio)
    {
        _audioRepositoryMock
            .Setup(repository => repository.GetFirstOrDefaultAsync(
                It.IsAny<Expression<Func<AudioEntity, bool>>>(),
                It.IsAny<Func<IQueryable<AudioEntity>, IIncludableQueryable<AudioEntity, object>>>()))
            .ReturnsAsync(audio);
    }

    private void SetupSaveChanges(int affectedRows)
    {
        _repositoryWrapperMock
            .Setup(wrapper => wrapper.SaveChangesAsync())
            .ReturnsAsync(affectedRows);
    }
}
