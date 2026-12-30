using FluentAssertions;
using FluentResults;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Moq;
using Streetcode.BLL.DTO.Streetcode;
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
        DateTime endDate = new(1913, 8, 1);
        existing.EventEndOrPersonDeathDate = endDate;
        existing.StartDatePrecision = StreetcodeDatePrecision.Year;
        existing.EndDatePrecision = StreetcodeDatePrecision.Month;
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
        UpdateStreetcodeHandler handler = new(repositories.Object, StreetcodeTestData.Mapper, _logger.Object);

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
        entry.Entity.EventEndOrPersonDeathDate.Should().Be(endDate);
        entry.Entity.StartDatePrecision.Should().Be(StreetcodeDatePrecision.Year);
        entry.Entity.EndDatePrecision.Should().Be(StreetcodeDatePrecision.Month);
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

    [Fact]
    public async Task Handle_OmittedEndDateBeforeNewStart_RejectsUpdateWithoutChangingRecord()
    {
        PersonStreetcode existing = Person();
        existing.EventStartOrPersonBirthDate = new DateTime(1600, 1, 1);
        existing.EventEndOrPersonDeathDate = new DateTime(1700, 1, 1);
        StreetcodeAdminFormDTO form = StreetcodeTestData.Form();
        form.EventStartOrPersonBirthDate = new DateTime(1814, 1, 1);
        Mock<IRepositoryWrapper> repositories = StreetcodeTestData.Repositories(existing);
        UpdateStreetcodeHandler handler = new(repositories.Object, StreetcodeTestData.Mapper, _logger.Object);

        Result<Unit> result = await handler.Handle(new UpdateStreetcodeCommand(42, form), default);

        result.IsFailed.Should().BeTrue();
        result.Errors.Should().ContainSingle(error => error.Message.Contains("end date"));
        _logger.Verify(log => log.LogError(It.IsAny<object>(), It.IsAny<string>()), Times.Once);
        repositories.Verify(r => r.SaveChangesAsync(), Times.Never);
        existing.EventStartOrPersonBirthDate.Should().Be(new DateTime(1600, 1, 1));
        existing.EventEndOrPersonDeathDate.Should().Be(new DateTime(1700, 1, 1));
    }

    [Fact]
    public async Task Handle_OmittedEndDateInSameMonth_UsesStoredEndPrecision()
    {
        PersonStreetcode existing = Person();
        existing.EventEndOrPersonDeathDate = new DateTime(1917, 3, 1);
        existing.EndDatePrecision = StreetcodeDatePrecision.Month;
        StreetcodeAdminFormDTO form = StreetcodeTestData.Form();
        form.EventStartOrPersonBirthDate = new DateTime(1917, 3, 15);
        form.StartDatePrecision = StreetcodeDatePrecision.Day;
        Mock<IRepositoryWrapper> repositories = StreetcodeTestData.Repositories(existing);
        UpdateStreetcodeHandler handler = new(repositories.Object, StreetcodeTestData.Mapper, _logger.Object);

        Result<Unit> result = await handler.Handle(new UpdateStreetcodeCommand(42, form), default);

        result.IsSuccess.Should().BeTrue();
        repositories.Verify(r => r.SaveChangesAsync(), Times.Once);
        existing.EventEndOrPersonDeathDate.Should().Be(new DateTime(1917, 3, 1));
        existing.EndDatePrecision.Should().Be(StreetcodeDatePrecision.Month);
    }

    [Theory]
    [InlineData(StreetcodeDatePrecision.Year, true)]
    [InlineData(StreetcodeDatePrecision.Day, false)]
    public async Task Handle_OmittedStartPrecision_UsesStoredStartPrecision(
        StreetcodeDatePrecision storedPrecision, bool valid)
    {
        PersonStreetcode existing = Person();
        existing.StartDatePrecision = storedPrecision;
        var form = new UpdateStreetcodeAdminFormDTO
        {
            Index = existing.Index,
            StreetcodeType = StreetcodeType.Person,
            Title = existing.Title,
            TransliterationUrl = existing.TransliterationUrl,
            DateString = "1917",
            EventStartOrPersonBirthDate = new DateTime(1917, 3, 15),
            EventEndOrPersonDeathDate = new DateTime(1917, 3, 1),
            EndDatePrecision = StreetcodeDatePrecision.Day,
        };
        Mock<IRepositoryWrapper> repositories = StreetcodeTestData.Repositories(existing);
        UpdateStreetcodeHandler handler = new(repositories.Object, StreetcodeTestData.Mapper, _logger.Object);

        Result<Unit> result = await handler.Handle(new UpdateStreetcodeCommand(42, form), default);

        result.IsSuccess.Should().Be(valid);
        repositories.Verify(r => r.SaveChangesAsync(), valid ? Times.Once() : Times.Never());
        existing.StartDatePrecision.Should().Be(storedPrecision);
    }

    [Fact]
    public async Task Handle_ExplicitNullEndDate_AllowsNewStartAfterOldEnd()
    {
        PersonStreetcode existing = Person();
        existing.EventStartOrPersonBirthDate = new DateTime(1600, 1, 1);
        existing.EventEndOrPersonDeathDate = new DateTime(1700, 1, 1);
        StreetcodeAdminFormDTO form = StreetcodeTestData.Form();
        form.EventStartOrPersonBirthDate = new DateTime(1814, 1, 1);
        form.EventEndOrPersonDeathDate = null;
        Mock<IRepositoryWrapper> repositories = StreetcodeTestData.Repositories(existing);
        UpdateStreetcodeHandler handler = new(repositories.Object, StreetcodeTestData.Mapper, _logger.Object);

        Result<Unit> result = await handler.Handle(new UpdateStreetcodeCommand(42, form), default);

        result.IsSuccess.Should().BeTrue();
        repositories.Verify(r => r.SaveChangesAsync(), Times.Once);
        existing.EventStartOrPersonBirthDate.Should().Be(new DateTime(1814, 1, 1));
        existing.EventEndOrPersonDeathDate.Should().BeNull();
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
