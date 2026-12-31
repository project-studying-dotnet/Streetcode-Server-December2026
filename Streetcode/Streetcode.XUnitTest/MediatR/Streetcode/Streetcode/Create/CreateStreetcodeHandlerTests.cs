using FluentAssertions;
using FluentResults;
using Moq;
using Streetcode.BLL.DTO.Streetcode;
using Streetcode.BLL.Interfaces.Logging;
using Streetcode.BLL.MediatR.Streetcode.Streetcode.Create;
using Streetcode.DAL.Entities.Streetcode;
using Streetcode.DAL.Enums;
using Streetcode.DAL.Repositories.Interfaces.Base;
using Xunit;

namespace Streetcode.XUnitTest.MediatR.Streetcode.Streetcode.Create;

[Trait("Feature", "Streetcode99")]
public class CreateStreetcodeHandlerTests
{
    private readonly Mock<ILoggerService> _logger = new();

    [Theory]
    [InlineData(StreetcodeType.Person)]
    [InlineData(StreetcodeType.Event)]
    public async Task Handle_ValidForm_ReturnsGeneratedId(StreetcodeType type)
    {
        StreetcodeAdminFormDTO form = StreetcodeTestData.Form();
        form.StreetcodeType = type;
        form.EventEndOrPersonDeathDate = new DateTime(1913, 8, 1);
        form.DateString = "13 (25) лютого 1871 – 1 серпня 1913";
        Mock<IRepositoryWrapper> repositories = StreetcodeTestData.Repositories();
        repositories.Setup(r => r.StreetcodeRepository.CreateAsync(It.IsAny<StreetcodeContent>()))
            .ReturnsAsync((StreetcodeContent row) =>
            {
                row.Id = 42;
                return row;
            });
        CreateStreetcodeHandler handler = new(repositories.Object, StreetcodeTestData.Mapper, _logger.Object);

        Result<int> result = await handler.Handle(new CreateStreetcodeCommand(form), default);

        result.IsSuccess.Should().BeTrue();
        result.Value.Should().Be(42);
        repositories.Verify(
            r => r.StreetcodeRepository.CreateAsync(It.Is<StreetcodeContent>(row =>
                row.EventStartOrPersonBirthDate == form.EventStartOrPersonBirthDate &&
                row.EventEndOrPersonDeathDate == form.EventEndOrPersonDeathDate &&
                row.DateString == form.DateString)),
            Times.Once);
    }

    [Theory]
    [InlineData(824, "free-url", true, false)]
    [InlineData(825, "lesia-ukrainka", false, true)]
    [InlineData(824, "lesia-ukrainka", true, true)]
    public async Task Handle_DuplicateFields_ReportsEachConflict(
        int index, string url, bool numberTaken, bool urlTaken)
    {
        StreetcodeContent existing = new() { Id = 42, Index = index, TransliterationUrl = url };
        CreateStreetcodeHandler handler = new(
            StreetcodeTestData.Repositories(existing).Object, StreetcodeTestData.Mapper, _logger.Object);

        Result<int> result = await handler.Handle(new CreateStreetcodeCommand(StreetcodeTestData.Form()), default);

        result.IsFailed.Should().BeTrue();
        _logger.Verify(log => log.LogError(It.IsAny<object>(), It.IsAny<string>()), Times.Once);
        result.Errors.Any(e => e.Message.Contains("number")).Should().Be(numberTaken);
        result.Errors.Any(e => e.Message.Contains("URL")).Should().Be(urlTaken);
    }

    [Fact]
    public async Task Handle_NumberAndUrlTakenByDifferentRecords_ReturnsBothErrors()
    {
        StreetcodeContent first = new() { Id = 1, Index = 824, TransliterationUrl = "another" };
        StreetcodeContent second = new() { Id = 2, Index = 825, TransliterationUrl = "lesia-ukrainka" };
        CreateStreetcodeHandler handler = new(
            StreetcodeTestData.Repositories(first, second).Object, StreetcodeTestData.Mapper, _logger.Object);

        Result<int> result = await handler.Handle(new CreateStreetcodeCommand(StreetcodeTestData.Form()), default);

        result.IsFailed.Should().BeTrue();
        _logger.Verify(log => log.LogError(It.IsAny<object>(), It.IsAny<string>()), Times.Once);
        result.Errors.Should().HaveCount(2);
        result.Errors.Should().Contain(e => e.Message.Contains("number"));
        result.Errors.Should().Contain(e => e.Message.Contains("URL"));
    }

    [Fact]
    public async Task Handle_MissingType_ReturnsFailure()
    {
        StreetcodeAdminFormDTO form = StreetcodeTestData.Form();
        form.StreetcodeType = null;
        CreateStreetcodeHandler handler = new(StreetcodeTestData.Repositories().Object, StreetcodeTestData.Mapper, _logger.Object);

        Result<int> result = await handler.Handle(new CreateStreetcodeCommand(form), default);

        result.IsFailed.Should().BeTrue();
        _logger.Verify(log => log.LogError(It.IsAny<object>(), It.IsAny<string>()), Times.Once);
    }

    [Fact]
    public async Task Handle_NoChangesSaved_ReturnsFailure()
    {
        Mock<IRepositoryWrapper> repositories = StreetcodeTestData.Repositories();
        repositories.Setup(r => r.SaveChangesAsync()).ReturnsAsync(0);
        CreateStreetcodeHandler handler = new(repositories.Object, StreetcodeTestData.Mapper, _logger.Object);

        Result<int> result = await handler.Handle(new CreateStreetcodeCommand(StreetcodeTestData.Form()), default);

        result.IsFailed.Should().BeTrue();
        _logger.Verify(log => log.LogError(It.IsAny<object>(), It.IsAny<string>()), Times.Once);
        result.Errors.Should().NotBeEmpty();
    }
}
