using FluentAssertions;
using FluentResults;
using MediatR;
using Moq;
using Streetcode.BLL.DTO.Streetcode;
using Streetcode.BLL.Interfaces.Logging;
using Streetcode.BLL.MediatR.Streetcode.Streetcode.Update;
using Streetcode.DAL.Entities.Streetcode;
using Streetcode.DAL.Entities.Streetcode.Types;
using Streetcode.DAL.Enums;
using Streetcode.DAL.Repositories.Interfaces.Base;
using Xunit;

namespace Streetcode.XUnitTest.MediatR.Streetcode.Streetcode.Update;

[Trait("Feature", "Streetcode99")]
public class UpdateStreetcodeHandlerTests
{
    private readonly Mock<ILoggerService> _logger = new();

    [Theory]
    [InlineData(StreetcodeStatus.Draft)]
    [InlineData(StreetcodeStatus.Published)]
    public async Task Handle_OwnNumberAndUrl_UpdatesTitleAndPreservesOtherContent(StreetcodeStatus status)
    {
        PersonStreetcode existing = Person();
        existing.Status = status;
        StreetcodeAdminFormDTO form = StreetcodeTestData.Form();
        form.Title = "Нова назва";
        UpdateStreetcodeHandler handler = new(
            StreetcodeTestData.Repositories(existing).Object, StreetcodeTestData.Mapper, _logger.Object);

        Result<Unit> result = await handler.Handle(new UpdateStreetcodeCommand(42, form), default);

        result.IsSuccess.Should().BeTrue();
        existing.Title.Should().Be(form.Title);
        existing.Id.Should().Be(42);
        existing.Status.Should().Be(status);
        existing.Teaser.Should().Be("Тизер");
        existing.ViewCount.Should().Be(100);
    }

    [Theory]
    [InlineData(825, "free-url")]
    [InlineData(826, "taken-url")]
    public async Task Handle_AnotherRecordsNumberOrUrl_RejectsChange(int index, string url)
    {
        PersonStreetcode existing = Person();
        StreetcodeContent other = new() { Id = 17, Index = 825, TransliterationUrl = "taken-url" };
        StreetcodeAdminFormDTO form = StreetcodeTestData.Form();
        form.Index = index;
        form.TransliterationUrl = url;
        UpdateStreetcodeHandler handler = new(
            StreetcodeTestData.Repositories(existing, other).Object, StreetcodeTestData.Mapper, _logger.Object);

        Result<Unit> result = await handler.Handle(new UpdateStreetcodeCommand(42, form), default);

        result.IsFailed.Should().BeTrue();
        _logger.Verify(log => log.LogError(It.IsAny<object>(), It.IsAny<string>()), Times.Once);
        existing.Index.Should().Be(824);
        existing.TransliterationUrl.Should().Be("lesia-ukrainka");
    }

    [Theory]
    [InlineData(42)]
    [InlineData(99)]
    public async Task Handle_DeletedOrMissingRecord_ReturnsFailure(int id)
    {
        PersonStreetcode deleted = Person();
        deleted.Status = StreetcodeStatus.Deleted;
        UpdateStreetcodeHandler handler = new(
            StreetcodeTestData.Repositories(deleted).Object, StreetcodeTestData.Mapper, _logger.Object);

        Result<Unit> result = await handler.Handle(new UpdateStreetcodeCommand(id, StreetcodeTestData.Form()), default);

        result.IsFailed.Should().BeTrue();
        _logger.Verify(log => log.LogError(It.IsAny<object>(), It.IsAny<string>()), Times.Once);
        deleted.Title.Should().Be("Стара назва");
    }

    [Fact]
    public async Task Handle_MissingType_RejectsUpdateToEvent()
    {
        EventStreetcode existing = new() { Id = 42, Title = "Подія" };
        StreetcodeAdminFormDTO form = StreetcodeTestData.Form();
        form.StreetcodeType = null;
        UpdateStreetcodeHandler handler = new(
            StreetcodeTestData.Repositories(existing).Object, StreetcodeTestData.Mapper, _logger.Object);

        Result<Unit> result = await handler.Handle(new UpdateStreetcodeCommand(42, form), default);

        result.IsFailed.Should().BeTrue();
        _logger.Verify(log => log.LogError(It.IsAny<object>(), It.IsAny<string>()), Times.Once);
        existing.Title.Should().Be("Подія");
    }

    [Fact]
    public async Task Handle_NoChangesSaved_ReturnsFailure()
    {
        Mock<IRepositoryWrapper> repositories = StreetcodeTestData.Repositories(Person());
        repositories.Setup(r => r.SaveChangesAsync()).ReturnsAsync(0);
        UpdateStreetcodeHandler handler = new(repositories.Object, StreetcodeTestData.Mapper, _logger.Object);

        Result<Unit> result = await handler.Handle(new UpdateStreetcodeCommand(42, StreetcodeTestData.Form()), default);

        result.IsFailed.Should().BeTrue();
        _logger.Verify(log => log.LogError(It.IsAny<object>(), It.IsAny<string>()), Times.Once);
        result.Errors.Should().NotBeEmpty();
    }

    private static PersonStreetcode Person() => new()
    {
        Id = 42,
        Index = 824,
        Title = "Стара назва",
        TransliterationUrl = "lesia-ukrainka",
        Teaser = "Тизер",
        ViewCount = 100,
    };
}
