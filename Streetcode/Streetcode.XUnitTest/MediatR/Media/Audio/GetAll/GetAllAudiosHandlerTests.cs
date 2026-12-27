using System.Linq.Expressions;
using AutoMapper;
using FluentAssertions;
using Microsoft.EntityFrameworkCore.Query;
using Moq;
using Repositories.Interfaces;
using Streetcode.BLL.DTO.Media.Audio;
using Streetcode.BLL.Interfaces.BlobStorage;
using Streetcode.BLL.Interfaces.Logging;
using Streetcode.BLL.MediatR.Media.Audio.GetAll;
using Streetcode.DAL.Repositories.Interfaces.Base;
using Xunit;
using AudioEntity = Streetcode.DAL.Entities.Media.Audio;

namespace Streetcode.XUnitTest.MediatR.Media.Audio.GetAll;

public class GetAllAudiosHandlerTests
{
    private readonly Mock<IRepositoryWrapper> _repositoryWrapperMock = new();
    private readonly Mock<IAudioRepository> _audioRepositoryMock = new();
    private readonly Mock<IMapper> _mapperMock = new();
    private readonly Mock<IBlobService> _blobServiceMock = new();
    private readonly Mock<ILoggerService> _loggerMock = new();
    private readonly GetAllAudiosHandler _handler;

    public GetAllAudiosHandlerTests()
    {
        _repositoryWrapperMock
            .Setup(wrapper => wrapper.AudioRepository)
            .Returns(_audioRepositoryMock.Object);

        _handler = new GetAllAudiosHandler(
            _repositoryWrapperMock.Object,
            _mapperMock.Object,
            _blobServiceMock.Object,
            _loggerMock.Object);
    }

    [Fact]
    public async Task Handle_AudiosExist_ReturnsOkWithBase64FromBlobStorage()
    {
        var audios = new List<AudioEntity> { new() { Id = 1 }, new() { Id = 2 } };
        var audioDtos = new List<AudioDTO>
        {
            new() { Id = 1, BlobName = "first.mp3" },
            new() { Id = 2, BlobName = "second.mp3" },
        };

        SetupGetAllAsync(audios);
        SetupMapper(audios, audioDtos);
        _blobServiceMock
            .Setup(service => service.FindFileInStorageAsBase64("first.mp3"))
            .Returns("first-base64");
        _blobServiceMock
            .Setup(service => service.FindFileInStorageAsBase64("second.mp3"))
            .Returns("second-base64");

        var result = await _handler.Handle(new GetAllAudiosQuery(), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        result.Value.Should().BeSameAs(audioDtos);
        result.Value.Select(audio => audio.Base64).Should().Equal("first-base64", "second-base64");
        VerifyNothingLogged();
    }

    [Fact]
    public async Task Handle_NoAudios_ReturnsOkWithEmptyCollectionWithoutCallingBlobStorage()
    {
        var audios = new List<AudioEntity>();

        SetupGetAllAsync(audios);
        SetupMapper(audios, new List<AudioDTO>());

        var result = await _handler.Handle(new GetAllAudiosQuery(), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        result.Value.Should().BeEmpty();
        _blobServiceMock.Verify(
            service => service.FindFileInStorageAsBase64(It.IsAny<string>()),
            Times.Never);
        VerifyNothingLogged();
    }

    [Fact]
    public async Task Handle_RepositoryReturnsNull_ReturnsFailAndLogsError()
    {
        const string expectedError = "Cannot find any audios";
        var query = new GetAllAudiosQuery();

        SetupGetAllAsync(null);

        var result = await _handler.Handle(query, CancellationToken.None);

        result.IsFailed.Should().BeTrue();
        result.Errors.Should().ContainSingle()
            .Which.Message.Should().Be(expectedError);
        _loggerMock.Verify(logger => logger.LogError(query, expectedError), Times.Once);
        _mapperMock.Verify(
            mapper => mapper.Map<IEnumerable<AudioDTO>>(It.IsAny<object>()),
            Times.Never);
        _blobServiceMock.Verify(
            service => service.FindFileInStorageAsBase64(It.IsAny<string>()),
            Times.Never);
    }

    private void SetupGetAllAsync(IEnumerable<AudioEntity>? audios)
    {
        _audioRepositoryMock
            .Setup(repository => repository.GetAllAsync(
                It.IsAny<Expression<Func<AudioEntity, bool>>>(),
                It.IsAny<Func<IQueryable<AudioEntity>, IIncludableQueryable<AudioEntity, object>>>()))
            .ReturnsAsync(audios!);
    }

    private void SetupMapper(IEnumerable<AudioEntity> audios, IEnumerable<AudioDTO> audioDtos)
    {
        _mapperMock
            .Setup(mapper => mapper.Map<IEnumerable<AudioDTO>>(audios))
            .Returns(audioDtos);
    }

    private void VerifyNothingLogged()
    {
        _loggerMock.Verify(
            logger => logger.LogError(It.IsAny<object>(), It.IsAny<string>()),
            Times.Never);
    }
}
