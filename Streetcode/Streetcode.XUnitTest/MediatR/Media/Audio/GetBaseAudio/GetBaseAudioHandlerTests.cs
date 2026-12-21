using System.Linq.Expressions;
using FluentAssertions;
using Microsoft.EntityFrameworkCore.Query;
using Moq;
using Repositories.Interfaces;
using Streetcode.BLL.Interfaces.BlobStorage;
using Streetcode.BLL.Interfaces.Logging;
using Streetcode.BLL.MediatR.Media.Audio.GetBaseAudio;
using Streetcode.DAL.Repositories.Interfaces.Base;
using Xunit;
using AudioEntity = Streetcode.DAL.Entities.Media.Audio;

namespace Streetcode.XUnitTest.MediatR.Media.Audio.GetBaseAudio;

public class GetBaseAudioHandlerTests
{
    private const int AudioId = 4;
    private const string BlobName = "blob-name.mp3";

    private readonly Mock<IRepositoryWrapper> _repositoryWrapperMock = new();
    private readonly Mock<IAudioRepository> _audioRepositoryMock = new();
    private readonly Mock<IBlobService> _blobServiceMock = new();
    private readonly Mock<ILoggerService> _loggerMock = new();
    private readonly GetBaseAudioHandler _handler;

    public GetBaseAudioHandlerTests()
    {
        _repositoryWrapperMock
            .Setup(wrapper => wrapper.AudioRepository)
            .Returns(_audioRepositoryMock.Object);

        _handler = new GetBaseAudioHandler(
            _blobServiceMock.Object,
            _repositoryWrapperMock.Object,
            _loggerMock.Object);
    }

    [Fact]
    public async Task Handle_AudioExists_ReturnsOkWithStreamFromBlobStorage()
    {
        using var stream = new MemoryStream(new byte[] { 1, 2, 3 });

        SetupGetFirstOrDefaultAsync(new AudioEntity { Id = AudioId, BlobName = BlobName });
        _blobServiceMock
            .Setup(service => service.FindFileInStorageAsMemoryStream(BlobName))
            .Returns(stream);

        var result = await _handler.Handle(new GetBaseAudioQuery(AudioId), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        result.Value.Should().BeSameAs(stream);
        _loggerMock.Verify(
            logger => logger.LogError(It.IsAny<object>(), It.IsAny<string>()),
            Times.Never);
    }

    [Fact]
    public async Task Handle_AudioNotFound_ReturnsFailWithIdAndLogsError()
    {
        var expectedError = $"Cannot find an audio with corresponding id: {AudioId}";
        var query = new GetBaseAudioQuery(AudioId);

        SetupGetFirstOrDefaultAsync(null);

        var result = await _handler.Handle(query, CancellationToken.None);

        result.IsFailed.Should().BeTrue();
        result.Errors.Should().ContainSingle()
            .Which.Message.Should().Be(expectedError);
        _loggerMock.Verify(logger => logger.LogError(query, expectedError), Times.Once);
        _blobServiceMock.Verify(
            service => service.FindFileInStorageAsMemoryStream(It.IsAny<string>()),
            Times.Never);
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

        await _handler.Handle(new GetBaseAudioQuery(AudioId), CancellationToken.None);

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
}
