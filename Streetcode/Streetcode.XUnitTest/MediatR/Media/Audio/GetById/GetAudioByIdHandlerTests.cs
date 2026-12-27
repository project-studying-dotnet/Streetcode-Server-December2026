using System.Linq.Expressions;
using AutoMapper;
using FluentAssertions;
using Microsoft.EntityFrameworkCore.Query;
using Moq;
using Repositories.Interfaces;
using Streetcode.BLL.DTO.Media.Audio;
using Streetcode.BLL.Interfaces.BlobStorage;
using Streetcode.BLL.Interfaces.Logging;
using Streetcode.BLL.MediatR.Media.Audio.GetById;
using Streetcode.DAL.Repositories.Interfaces.Base;
using Xunit;
using AudioEntity = Streetcode.DAL.Entities.Media.Audio;

namespace Streetcode.XUnitTest.MediatR.Media.Audio.GetById;

public class GetAudioByIdHandlerTests
{
    private const int AudioId = 5;

    private readonly Mock<IRepositoryWrapper> _repositoryWrapperMock = new();
    private readonly Mock<IAudioRepository> _audioRepositoryMock = new();
    private readonly Mock<IMapper> _mapperMock = new();
    private readonly Mock<IBlobService> _blobServiceMock = new();
    private readonly Mock<ILoggerService> _loggerMock = new();
    private readonly GetAudioByIdHandler _handler;

    public GetAudioByIdHandlerTests()
    {
        _repositoryWrapperMock
            .Setup(wrapper => wrapper.AudioRepository)
            .Returns(_audioRepositoryMock.Object);

        _handler = new GetAudioByIdHandler(
            _repositoryWrapperMock.Object,
            _mapperMock.Object,
            _blobServiceMock.Object,
            _loggerMock.Object);
    }

    [Fact]
    public async Task Handle_AudioExists_ReturnsOkWithBase64FromBlobStorage()
    {
        var audio = new AudioEntity { Id = AudioId, BlobName = "blob-name.mp3" };
        var audioDto = new AudioDTO { Id = AudioId, BlobName = "blob-name.mp3" };

        SetupGetFirstOrDefaultAsync(audio);
        _mapperMock
            .Setup(mapper => mapper.Map<AudioDTO>(audio))
            .Returns(audioDto);
        _blobServiceMock
            .Setup(service => service.FindFileInStorageAsBase64("blob-name.mp3"))
            .Returns("audio-base64");

        var result = await _handler.Handle(new GetAudioByIdQuery(AudioId), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        result.Value.Should().BeSameAs(audioDto);
        result.Value.Base64.Should().Be("audio-base64");
        _loggerMock.Verify(
            logger => logger.LogError(It.IsAny<object>(), It.IsAny<string>()),
            Times.Never);
    }

    [Fact]
    public async Task Handle_AudioNotFound_ReturnsFailWithIdAndLogsError()
    {
        var expectedError = $"Cannot find an audio with corresponding id: {AudioId}";
        var query = new GetAudioByIdQuery(AudioId);

        SetupGetFirstOrDefaultAsync(null);

        var result = await _handler.Handle(query, CancellationToken.None);

        result.IsFailed.Should().BeTrue();
        result.Errors.Should().ContainSingle()
            .Which.Message.Should().Be(expectedError);
        _loggerMock.Verify(logger => logger.LogError(query, expectedError), Times.Once);
        _mapperMock.Verify(
            mapper => mapper.Map<AudioDTO>(It.IsAny<object>()),
            Times.Never);
        _blobServiceMock.Verify(
            service => service.FindFileInStorageAsBase64(It.IsAny<string>()),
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

        await _handler.Handle(new GetAudioByIdQuery(AudioId), CancellationToken.None);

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
