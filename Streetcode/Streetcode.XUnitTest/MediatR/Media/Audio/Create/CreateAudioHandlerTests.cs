using AutoMapper;
using FluentAssertions;
using Moq;
using Repositories.Interfaces;
using Streetcode.BLL.DTO.Media.Audio;
using Streetcode.BLL.Interfaces.BlobStorage;
using Streetcode.BLL.Interfaces.Logging;
using Streetcode.BLL.MediatR.Media.Audio.Create;
using Streetcode.DAL.Repositories.Interfaces.Base;
using Xunit;
using AudioEntity = Streetcode.DAL.Entities.Media.Audio;

namespace Streetcode.XUnitTest.MediatR.Media.Audio.Create;

public class CreateAudioHandlerTests
{
    private const string HashedBlobName = "hashed-blob-name";

    private readonly Mock<IRepositoryWrapper> _repositoryWrapperMock = new();
    private readonly Mock<IAudioRepository> _audioRepositoryMock = new();
    private readonly Mock<IMapper> _mapperMock = new();
    private readonly Mock<IBlobService> _blobServiceMock = new();
    private readonly Mock<ILoggerService> _loggerMock = new();
    private readonly CreateAudioHandler _handler;

    public CreateAudioHandlerTests()
    {
        _repositoryWrapperMock
            .Setup(wrapper => wrapper.AudioRepository)
            .Returns(_audioRepositoryMock.Object);

        _handler = new CreateAudioHandler(
            _blobServiceMock.Object,
            _repositoryWrapperMock.Object,
            _mapperMock.Object,
            _loggerMock.Object);
    }

    [Fact]
    public async Task Handle_SaveSucceeds_ReturnsOkWithCreatedAudio()
    {
        var createDto = CreateAudioDto();
        var audio = new AudioEntity { Title = createDto.Title };
        var audioDto = new AudioDTO { Id = 1, BlobName = $"{HashedBlobName}.mp3" };

        SetupBlobStorage();
        SetupMapper(createDto, audio, audioDto);
        SetupSaveChanges(1);

        var result = await _handler.Handle(new CreateAudioCommand(createDto), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        result.Value.Should().BeSameAs(audioDto);
        VerifyNothingLogged();
    }

    [Fact]
    public async Task Handle_SaveSucceeds_SavesFileInBlobStorageAndSetsBlobNameWithExtension()
    {
        var createDto = CreateAudioDto();
        var audio = new AudioEntity { Title = createDto.Title };

        SetupBlobStorage();
        SetupMapper(createDto, audio, new AudioDTO());
        SetupSaveChanges(1);

        await _handler.Handle(new CreateAudioCommand(createDto), CancellationToken.None);

        _blobServiceMock.Verify(
            service => service.SaveFileInStorage(createDto.BaseFormat!, createDto.Title!, createDto.Extension!),
            Times.Once);
        audio.BlobName.Should().Be($"{HashedBlobName}.mp3");
        _audioRepositoryMock.Verify(repository => repository.CreateAsync(audio), Times.Once);
        _repositoryWrapperMock.Verify(wrapper => wrapper.SaveChangesAsync(), Times.Once);
    }

    [Fact]
    public async Task Handle_NothingSavedToDatabase_ReturnsFailAndLogsError()
    {
        const string expectedError = "Failed to create an audio";
        var createDto = CreateAudioDto();
        var command = new CreateAudioCommand(createDto);

        SetupBlobStorage();
        SetupMapper(createDto, new AudioEntity(), new AudioDTO());
        SetupSaveChanges(0);

        var result = await _handler.Handle(command, CancellationToken.None);

        result.IsFailed.Should().BeTrue();
        result.Errors.Should().ContainSingle()
            .Which.Message.Should().Be(expectedError);
        _loggerMock.Verify(logger => logger.LogError(command, expectedError), Times.Once);
    }

    private static AudioFileBaseCreateDTO CreateAudioDto()
    {
        return new AudioFileBaseCreateDTO
        {
            Title = "Title",
            BaseFormat = "base64-content",
            MimeType = "audio/mpeg",
            Extension = "mp3",
            Description = "Description",
        };
    }

    private void SetupBlobStorage()
    {
        _blobServiceMock
            .Setup(service => service.SaveFileInStorage(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>()))
            .Returns(HashedBlobName);
    }

    private void SetupMapper(AudioFileBaseCreateDTO createDto, AudioEntity audio, AudioDTO audioDto)
    {
        _mapperMock
            .Setup(mapper => mapper.Map<AudioEntity>(createDto))
            .Returns(audio);
        _mapperMock
            .Setup(mapper => mapper.Map<AudioDTO>(audio))
            .Returns(audioDto);
    }

    private void SetupSaveChanges(int affectedRows)
    {
        _audioRepositoryMock
            .Setup(repository => repository.CreateAsync(It.IsAny<AudioEntity>()))
            .ReturnsAsync((AudioEntity entity) => entity);
        _repositoryWrapperMock
            .Setup(wrapper => wrapper.SaveChangesAsync())
            .ReturnsAsync(affectedRows);
    }

    private void VerifyNothingLogged()
    {
        _loggerMock.Verify(
            logger => logger.LogError(It.IsAny<object>(), It.IsAny<string>()),
            Times.Never);
    }
}
