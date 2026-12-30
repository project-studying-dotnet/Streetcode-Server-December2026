using FluentAssertions;
using FluentResults;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Moq;
using Streetcode.BLL.DTO.Streetcode;
using Streetcode.BLL.DTO.Streetcode.TextContent.Fact;
using Streetcode.BLL.Interfaces.Facts;
using Streetcode.BLL.Interfaces.Logging;
using Streetcode.BLL.MediatR.Streetcode.Streetcode.Update;
using Streetcode.DAL.Entities.Streetcode;
using Streetcode.DAL.Entities.Streetcode.Types;
using Streetcode.DAL.Enums;
using Streetcode.DAL.Persistence;
using Streetcode.DAL.Repositories.Interfaces.Base;
using Xunit;

namespace Streetcode.XUnitTest.MediatR.Streetcode.Streetcode.Update;

[Trait("Feature", "Streetcode99")]
public class UpdateStreetcodeHandlerTests
{
    private readonly Mock<ILoggerService> _logger = new();
    private readonly Mock<IFactsService> _facts = StreetcodeTestData.Facts();

    [Theory]
    [InlineData(StreetcodeType.Event)]
    [InlineData(StreetcodeType.Person)]
    public async Task Handle_TypeChanged_UpdatesDiscriminatorAndNamesOnSameRow(StreetcodeType target)
    {
        using StreetcodeDbContext context = new(new DbContextOptionsBuilder<StreetcodeDbContext>()
            .UseSqlServer("Server=unused")
            .Options);
        StreetcodeContent existing = target == StreetcodeType.Event
            ? new PersonStreetcode { FirstName = "Old", LastName = "Name" }
            : new EventStreetcode();
        existing.Id = 42;
        existing.ViewCount = 100;
        existing.Status = StreetcodeStatus.Published;
        Mock<IRepositoryWrapper> repositories = StreetcodeTestData.Repositories(existing);
        var repository = Mock.Get(repositories.Object.StreetcodeRepository);
        repository.Setup(r => r.Entry(It.IsAny<StreetcodeContent>()))
            .Returns((StreetcodeContent row) => context.Entry(row));
        repository.Setup(r => r.Attach(It.IsAny<StreetcodeContent>()))
            .Callback((StreetcodeContent row) => context.Attach(row));
        StreetcodeAdminFormDTO form = StreetcodeTestData.Form();
        form.StreetcodeType = target;
        UpdateStreetcodeHandler handler = new(repositories.Object, StreetcodeTestData.Mapper, _logger.Object, _facts.Object);

        Result<Unit> result = await handler.Handle(new UpdateStreetcodeCommand(42, form), default);

        result.IsSuccess.Should().BeTrue();
        repositories.Verify(r => r.SaveChangesAsync(), Times.Once);
        var entry = context.ChangeTracker.Entries<StreetcodeContent>().Single();
        var discriminator = entry.Property<string>(StreetcodeTypeDiscriminators.DiscriminatorName);
        discriminator.IsModified.Should().BeTrue();
        discriminator.CurrentValue.Should().Be(target == StreetcodeType.Person
            ? StreetcodeTypeDiscriminators.StreetcodePersonType
            : StreetcodeTypeDiscriminators.StreetcodeEventType);
        entry.Entity.Id.Should().Be(42);
        entry.Entity.ViewCount.Should().Be(100);
        entry.Entity.Status.Should().Be(StreetcodeStatus.Published);

        // Person-to-event keeps the tracked person until the row is reloaded.
        PersonStreetcode tracked = entry.Entity.Should().BeOfType<PersonStreetcode>().Subject;
        tracked.FirstName.Should().Be(target == StreetcodeType.Person ? form.FirstName : string.Empty);
        tracked.LastName.Should().Be(target == StreetcodeType.Person ? form.LastName : string.Empty);
    }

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
            StreetcodeTestData.Repositories(existing).Object, StreetcodeTestData.Mapper, _logger.Object, _facts.Object);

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
            StreetcodeTestData.Repositories(existing, other).Object, StreetcodeTestData.Mapper, _logger.Object, _facts.Object);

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
            StreetcodeTestData.Repositories(deleted).Object, StreetcodeTestData.Mapper, _logger.Object, _facts.Object);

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
            StreetcodeTestData.Repositories(existing).Object, StreetcodeTestData.Mapper, _logger.Object, _facts.Object);

        Result<Unit> result = await handler.Handle(new UpdateStreetcodeCommand(42, form), default);

        result.IsFailed.Should().BeTrue();
        _logger.Verify(log => log.LogError(It.IsAny<object>(), It.IsAny<string>()), Times.Once);
        existing.Title.Should().Be("Подія");
    }

    [Fact]
    public async Task Handle_FactsAreRejected_ReturnsErrorWithoutSaving()
    {
        PersonStreetcode existing = Person();
        StreetcodeAdminFormDTO form = StreetcodeTestData.Form();
        form.Facts.Add(new FactUpdateCreateDto());
        _facts.Setup(f => f.ApplyChangesAsync(existing, form.Facts))
            .ReturnsAsync(Result.Fail("Wrong fact"));
        Mock<IRepositoryWrapper> repositories = StreetcodeTestData.Repositories(existing);
        UpdateStreetcodeHandler handler = new(repositories.Object, StreetcodeTestData.Mapper, _logger.Object, _facts.Object);

        Result<Unit> result = await handler.Handle(new UpdateStreetcodeCommand(42, form), default);

        result.Errors.Should().ContainSingle().Which.Message.Should().Be("Wrong fact");
        repositories.Verify(r => r.SaveChangesAsync(), Times.Never);
    }

    [Fact]
    public async Task Handle_NoChangesSaved_ReturnsFailure()
    {
        Mock<IRepositoryWrapper> repositories = StreetcodeTestData.Repositories(Person());
        repositories.Setup(r => r.SaveChangesAsync()).ReturnsAsync(0);
        UpdateStreetcodeHandler handler = new(repositories.Object, StreetcodeTestData.Mapper, _logger.Object, _facts.Object);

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
