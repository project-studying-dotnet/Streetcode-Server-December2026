using FluentAssertions;
using FluentResults;
using Moq;
using Streetcode.BLL.DTO.Streetcode;
using Streetcode.BLL.Interfaces.Logging;
using Streetcode.BLL.MediatR.Streetcode.Streetcode.GetForEdit;
using Streetcode.DAL.Entities.Streetcode;
using Streetcode.DAL.Entities.Streetcode.Types;
using Streetcode.DAL.Enums;
using Xunit;

namespace Streetcode.XUnitTest.MediatR.Streetcode.Streetcode.GetForEdit;

[Trait("Feature", "Streetcode99")]
public class GetStreetcodeForEditHandlerTests
{
    private readonly Mock<ILoggerService> _logger = new();

    [Theory]
    [InlineData(StreetcodeStatus.Draft)]
    [InlineData(StreetcodeStatus.Published)]
    public async Task Handle_ExistingPerson_ReturnsEditableFields(StreetcodeStatus status)
    {
        PersonStreetcode person = new()
        {
            Id = 42,
            Status = status,
            Index = 824,
            Title = "Леся Українка",
            FirstName = "Леся",
            LastName = "Українка",
            Alias = "Поетеса",
            TransliterationUrl = "lesia-ukrainka",
            EventStartOrPersonBirthDate = new DateTime(1871, 2, 25),
            DateString = "1871",
        };
        EventStreetcode other = new() { Id = 7 };
        GetStreetcodeForEditHandler handler = new(
            StreetcodeTestData.Repositories(other, person).Object, StreetcodeTestData.Mapper, _logger.Object);

        Result<StreetcodeAdminFormDTO> result = await handler.Handle(new GetStreetcodeForEditQuery(42), default);

        result.IsSuccess.Should().BeTrue();
        StreetcodeAdminFormDTO expected = StreetcodeTestData.Form();
        expected.Alias = "Поетеса";
        result.Value.IsPublished.Should().Be(status == StreetcodeStatus.Published);
        result.Value.Should().BeEquivalentTo(expected, options => options.Excluding(x => x.IsPublished));
    }

    [Fact]
    public async Task Handle_Event_ReturnsEventWithoutNames()
    {
        EventStreetcode item = new() { Id = 12, Title = "Подія", Status = StreetcodeStatus.Draft };
        GetStreetcodeForEditHandler handler = new(
            StreetcodeTestData.Repositories(item).Object, StreetcodeTestData.Mapper, _logger.Object);

        Result<StreetcodeAdminFormDTO> result = await handler.Handle(new GetStreetcodeForEditQuery(12), default);

        result.IsSuccess.Should().BeTrue();
        result.Value.StreetcodeType.Should().Be(StreetcodeType.Event);
        result.Value.Title.Should().Be(item.Title);
        result.Value.FirstName.Should().BeNullOrEmpty();
        result.Value.LastName.Should().BeNullOrEmpty();
    }

    [Theory]
    [InlineData(42)]
    [InlineData(99)]
    public async Task Handle_DeletedOrMissingId_ReturnsFailure(int id)
    {
        StreetcodeContent deleted = new() { Id = 42, Status = StreetcodeStatus.Deleted };
        GetStreetcodeForEditHandler handler = new(
            StreetcodeTestData.Repositories(deleted).Object, StreetcodeTestData.Mapper, _logger.Object);

        Result<StreetcodeAdminFormDTO> result = await handler.Handle(new GetStreetcodeForEditQuery(id), default);

        result.IsFailed.Should().BeTrue();
        _logger.Verify(log => log.LogError(It.IsAny<object>(), It.IsAny<string>()), Times.Once);
        result.Errors.Should().NotBeEmpty();
    }
}
