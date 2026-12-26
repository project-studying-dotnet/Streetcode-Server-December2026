using System.Linq.Expressions;
using AutoMapper;
using FluentAssertions;
using Microsoft.EntityFrameworkCore.Query;
using Moq;
using Streetcode.BLL.DTO.Media.Audio;
using Streetcode.BLL.Interfaces.BlobStorage;
using Streetcode.BLL.Interfaces.Logging;
using Streetcode.BLL.MediatR.Media.Audio.GetByStreetcodeId;
using Streetcode.BLL.MediatR.ResultVariations;
using Streetcode.DAL.Entities.Streetcode;
using Streetcode.DAL.Repositories.Interfaces.Base;
using Streetcode.DAL.Repositories.Interfaces.Streetcode;
using Xunit;
using Microsoft.EntityFrameworkCore;
using Streetcode.DAL.Persistence;
using AudioEntity = Streetcode.DAL.Entities.Media.Audio;

namespace Streetcode.XUnitTest.MediatR.Media.Audio.GetByStreetcodeId;

public class GetAudioByStreetcodeIdQueryHandlerTests
{
    private const int StreetcodeId = 7;

    private readonly Mock<IRepositoryWrapper> _repositoryWrapperMock = new();
    private readonly Mock<IStreetcodeRepository> _streetcodeRepositoryMock = new();
    private readonly Mock<IMapper> _mapperMock = new();
    private readonly Mock<IBlobService> _blobServiceMock = new();
    private readonly Mock<ILoggerService> _loggerMock = new();
    private readonly GetAudioByStreetcodeIdQueryHandler _handler;

    public GetAudioByStreetcodeIdQueryHandlerTests()
    {
        _repositoryWrapperMock
            .Setup(wrapper => wrapper.StreetcodeRepository)
            .Returns(_streetcodeRepositoryMock.Object);

        _handler = new GetAudioByStreetcodeIdQueryHandler(
            _repositoryWrapperMock.Object,
            _mapperMock.Object,
            _blobServiceMock.Object,
            _loggerMock.Object);
    }

    [Fact]
    public async Task Handle_StreetcodeHasAudio_ReturnsOkWithBase64FromBlobStorage()
    {
        var audio = new AudioEntity { Id = 1, BlobName = "blob-name.mp3" };
        var audioDto = new AudioDTO { Id = 1, BlobName = "blob-name.mp3" };

        SetupGetFirstOrDefaultAsync(new StreetcodeContent { Id = StreetcodeId, Audio = audio });
        _mapperMock
            .Setup(mapper => mapper.Map<AudioDTO>(audio))
            .Returns(audioDto);
        _blobServiceMock
            .Setup(service => service.FindFileInStorageAsBase64("blob-name.mp3"))
            .Returns("audio-base64");

        var result = await _handler.Handle(new GetAudioByStreetcodeIdQuery(StreetcodeId), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        result.Value.Should().BeSameAs(audioDto);
        result.Value.Base64.Should().Be("audio-base64");
        VerifyNothingLogged();
    }

    [Fact]
    public async Task Handle_StreetcodeHasNoAudio_ReturnsNullResultWithoutCallingBlobStorage()
    {
        SetupGetFirstOrDefaultAsync(new StreetcodeContent { Id = StreetcodeId, Audio = null });

        var result = await _handler.Handle(new GetAudioByStreetcodeIdQuery(StreetcodeId), CancellationToken.None);

        result.Should().BeOfType<NullResult<AudioDTO>>();
        result.IsSuccess.Should().BeTrue();
        result.Value.Should().BeNull();
        _mapperMock.Verify(
            mapper => mapper.Map<AudioDTO>(It.IsAny<object>()),
            Times.Never);
        _blobServiceMock.Verify(
            service => service.FindFileInStorageAsBase64(It.IsAny<string>()),
            Times.Never);
        VerifyNothingLogged();
    }

    [Fact]
    public async Task Handle_StreetcodeNotFound_ReturnsFailWithIdAndLogsError()
    {
        var expectedError = $"Cannot find an audio with the corresponding streetcode id: {StreetcodeId}";
        var query = new GetAudioByStreetcodeIdQuery(StreetcodeId);

        SetupGetFirstOrDefaultAsync(null);

        var result = await _handler.Handle(query, CancellationToken.None);

        result.IsFailed.Should().BeTrue();
        result.Errors.Should().ContainSingle()
            .Which.Message.Should().Be(expectedError);
        _loggerMock.Verify(logger => logger.LogError(query, expectedError), Times.Once);
        _blobServiceMock.Verify(
            service => service.FindFileInStorageAsBase64(It.IsAny<string>()),
            Times.Never);
    }

    [Fact]
    public async Task Handle_AnyRequest_SearchesStreetcodeByRequestIdWithInclude()
    {
        Expression<Func<StreetcodeContent, bool>>? capturedPredicate = null;
        Func<IQueryable<StreetcodeContent>, IIncludableQueryable<StreetcodeContent, object>>? capturedInclude = null;

        _streetcodeRepositoryMock
            .Setup(repository => repository.GetFirstOrDefaultAsync(
                It.IsAny<Expression<Func<StreetcodeContent, bool>>>(),
                It.IsAny<Func<IQueryable<StreetcodeContent>, IIncludableQueryable<StreetcodeContent, object>>>()))
            .Callback((
                Expression<Func<StreetcodeContent, bool>>? predicate,
                Func<IQueryable<StreetcodeContent>, IIncludableQueryable<StreetcodeContent, object>>? include) =>
            {
                capturedPredicate = predicate;
                capturedInclude = include;
            })
            .ReturnsAsync((StreetcodeContent?)null);

        await _handler.Handle(new GetAudioByStreetcodeIdQuery(StreetcodeId), CancellationToken.None);

        capturedPredicate.Should().NotBeNull();
        var matches = capturedPredicate!.Compile();
        matches(new StreetcodeContent { Id = StreetcodeId }).Should().BeTrue();
        matches(new StreetcodeContent { Id = StreetcodeId + 1 }).Should().BeFalse();

        var options = new DbContextOptionsBuilder<StreetcodeDbContext>()
            .UseSqlServer("Server=unused")
            .Options;
        using var context = new StreetcodeDbContext(options);
        var queryWithInclude = capturedInclude!(context.Streetcodes);
        queryWithInclude.Expression.ToString().Should().Contain("Include(s => s.Audio)");
    }

    private void SetupGetFirstOrDefaultAsync(StreetcodeContent? streetcode)
    {
        _streetcodeRepositoryMock
            .Setup(repository => repository.GetFirstOrDefaultAsync(
                It.IsAny<Expression<Func<StreetcodeContent, bool>>>(),
                It.IsAny<Func<IQueryable<StreetcodeContent>, IIncludableQueryable<StreetcodeContent, object>>>()))
            .ReturnsAsync(streetcode);
    }

    private void VerifyNothingLogged()
    {
        _loggerMock.Verify(
            logger => logger.LogError(It.IsAny<object>(), It.IsAny<string>()),
            Times.Never);
    }
}
