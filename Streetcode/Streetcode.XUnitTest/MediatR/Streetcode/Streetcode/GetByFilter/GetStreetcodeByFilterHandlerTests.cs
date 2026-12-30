using FluentAssertions;
using Moq;
using Repositories.Interfaces;
using Streetcode.BLL.DTO.AdditionalContent.Filter;
using Streetcode.BLL.DTO.Streetcode;
using Streetcode.BLL.Interfaces.Logging;
using Streetcode.BLL.MediatR.Streetcode.Streetcode.GetByFilter;
using Streetcode.DAL.Entities.Media.Images;
using Streetcode.DAL.Entities.Streetcode;
using Streetcode.DAL.Entities.Timeline;
using Streetcode.DAL.Enums;
using Streetcode.DAL.Repositories.Interfaces.Base;
using Streetcode.DAL.Repositories.Interfaces.Streetcode;
using Streetcode.DAL.Repositories.Interfaces.Streetcode.TextContent;
using Streetcode.DAL.Repositories.Interfaces.Timeline;
using Streetcode.XUnitTest.Specifications;
using Xunit;
using FactEntity = Streetcode.DAL.Entities.Streetcode.TextContent.Fact;
using TextEntity = Streetcode.DAL.Entities.Streetcode.TextContent.Text;

namespace Streetcode.XUnitTest.MediatR.Streetcode.Streetcode.GetByFilter;

public class GetStreetcodeByFilterHandlerTests
{
    private const string SearchQuery = "козак";

    private readonly Mock<IRepositoryWrapper> _repositoryWrapperMock = new();
    private readonly Mock<IStreetcodeRepository> _streetcodeRepositoryMock = new();
    private readonly Mock<ITextRepository> _textRepositoryMock = new();
    private readonly Mock<IFactRepository> _factRepositoryMock = new();
    private readonly Mock<ITimelineRepository> _timelineRepositoryMock = new();
    private readonly Mock<IArtRepository> _artRepositoryMock = new();
    private readonly StreetcodeContent _published = CreateStreetcode(1, StreetcodeStatus.Published);
    private readonly StreetcodeContent _draft = CreateStreetcode(2, StreetcodeStatus.Draft);
    private readonly GetStreetcodeByFilterHandler _handler;

    public GetStreetcodeByFilterHandlerTests()
    {
        _repositoryWrapperMock
            .Setup(wrapper => wrapper.StreetcodeRepository)
            .Returns(_streetcodeRepositoryMock.Object);
        _repositoryWrapperMock
            .Setup(wrapper => wrapper.TextRepository)
            .Returns(_textRepositoryMock.Object);
        _repositoryWrapperMock
            .Setup(wrapper => wrapper.FactRepository)
            .Returns(_factRepositoryMock.Object);
        _repositoryWrapperMock
            .Setup(wrapper => wrapper.TimelineRepository)
            .Returns(_timelineRepositoryMock.Object);
        _repositoryWrapperMock
            .Setup(wrapper => wrapper.ArtRepository)
            .Returns(_artRepositoryMock.Object);

        _streetcodeRepositoryMock.SetupRows(new[] { _published, _draft });
        _textRepositoryMock.SetupRows(Array.Empty<TextEntity>());
        _factRepositoryMock.SetupRows(Array.Empty<FactEntity>());
        _timelineRepositoryMock.SetupRows(Array.Empty<TimelineItem>());
        _artRepositoryMock.SetupRows(Array.Empty<Art>());

        _handler = new GetStreetcodeByFilterHandler(
            _repositoryWrapperMock.Object,
            new Mock<ILoggerService>().Object);
    }

    [Theory]
    [InlineData("Про козаків", null, "", "Про козаків")]
    [InlineData("Title", "Славний козак", "", "Славний козак")]
    [InlineData("Title", null, "Жив собі козак", "Жив собі козак")]
    public async Task Handle_StreetcodeMatches_ReturnsMatchedFieldOfPublishedOnly(
        string title, string? alias, string teaser, string expectedContent)
    {
        // Arrange
        foreach (var streetcode in new[] { _published, _draft })
        {
            streetcode.Title = title;
            streetcode.Alias = alias;
            streetcode.Teaser = teaser;
        }

        // Act
        var results = await SearchAsync();

        // Assert
        var result = results.Should().ContainSingle().Subject;
        result.StreetcodeId.Should().Be(_published.Id);
        result.StreetcodeIndex.Should().Be(_published.Index);
        result.StreetcodeTransliterationUrl.Should().Be(_published.TransliterationUrl);
        result.Content.Should().Be(expectedContent);
        result.BlockName.Should().BeNull();
    }

    [Theory]
    [InlineData("Козак Мамай", "Content", "Козак Мамай")]
    [InlineData("Title", "Жив собі козак", "Жив собі козак")]
    public async Task Handle_TextMatches_ReturnsTextOfPublishedStreetcode(
        string title, string content, string expectedContent)
    {
        // Arrange
        _textRepositoryMock.SetupRows(new[] { _published, _draft }.Select(streetcode =>
            new TextEntity { Title = title, TextContent = content, Streetcode = streetcode }));

        // Act
        var results = await SearchAsync();

        // Assert
        ShouldBeSingle(results, expectedContent, "text");
    }

    [Theory]
    [InlineData("Козак Мамай", "Content")]
    [InlineData("Title", "Жив собі козак")]
    public async Task Handle_FactMatches_ReturnsTitleOfFactOfPublishedStreetcode(string title, string content)
    {
        // Arrange
        _factRepositoryMock.SetupRows(new[] { _published, _draft }.Select(streetcode =>
            new FactEntity { Title = title, FactContent = content, Streetcode = streetcode }));

        // Act
        var results = await SearchAsync();

        // Assert
        ShouldBeSingle(results, title, "wow-facts");
    }

    [Theory]
    [InlineData("Козак Мамай", null)]
    [InlineData("Title", "Жив собі козак")]
    public async Task Handle_TimelineItemMatches_ReturnsTitleOfItemOfPublishedStreetcode(string title, string? description)
    {
        // Arrange
        _timelineRepositoryMock.SetupRows(new[] { _published, _draft }.Select(streetcode =>
            new TimelineItem { Title = title, Description = description, Streetcode = streetcode }));

        // Act
        var results = await SearchAsync();

        // Assert
        ShouldBeSingle(results, title, "timeline");
    }

    [Fact]
    public async Task Handle_ArtMatches_ReturnsDescriptionOfArtOfPublishedStreetcode()
    {
        // Arrange
        _artRepositoryMock.SetupRows(new[] { _published, _draft }.Select(streetcode => new Art
        {
            Description = "Козак Мамай",
            StreetcodeArts = new List<StreetcodeArt> { new() { Streetcode = streetcode } },
        }));

        // Act
        var results = await SearchAsync();

        // Assert
        ShouldBeSingle(results, "Козак Мамай", "art-gallery");
    }

    [Fact]
    public async Task Handle_ArtBelongsToPublishedAndDraft_ReturnsOnlyPublishedStreetcode()
    {
        // Arrange
        _artRepositoryMock.SetupRows(new[]
        {
            new Art
            {
                Description = "Козак Мамай",
                StreetcodeArts = new List<StreetcodeArt> { new() { Streetcode = _draft }, new() { Streetcode = _published } },
            },
        });

        // Act
        var results = await SearchAsync();

        // Assert
        ShouldBeSingle(results, "Козак Мамай", "art-gallery");
    }

    [Fact]
    public async Task Handle_NothingMatches_ReturnsOkWithEmptyList()
    {
        // Arrange
        _textRepositoryMock.SetupRows(new[] { new TextEntity { Title = "Title", TextContent = "Content", Streetcode = _published } });
        _factRepositoryMock.SetupRows(new[] { new FactEntity { Title = "Title", FactContent = "Content", Streetcode = _published } });
        _timelineRepositoryMock.SetupRows(new[] { new TimelineItem { Title = "Title", Streetcode = _published } });
        _artRepositoryMock.SetupRows(new[]
        {
            new Art { StreetcodeArts = new List<StreetcodeArt> { new() { Streetcode = _published } } },
        });

        // Act
        var results = await SearchAsync();

        // Assert
        results.Should().BeEmpty();
    }

    private static StreetcodeContent CreateStreetcode(int id, StreetcodeStatus status)
    {
        return new StreetcodeContent
        {
            Id = id,
            Index = id + 100,
            Status = status,
            Title = "Title",
            Teaser = string.Empty,
            TransliterationUrl = $"streetcode-{id}",
        };
    }

    private void ShouldBeSingle(List<StreetcodeFilterResultDTO> results, string expectedContent, string expectedBlock)
    {
        var result = results.Should().ContainSingle().Subject;
        result.StreetcodeId.Should().Be(_published.Id);
        result.Content.Should().Be(expectedContent);
        result.BlockName.Should().Be(expectedBlock);
    }

    private async Task<List<StreetcodeFilterResultDTO>> SearchAsync()
    {
        var query = new GetStreetcodeByFilterQuery(new StreetcodeFilterRequestDTO { SearchQuery = SearchQuery });
        var result = await _handler.Handle(query, CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        return result.Value;
    }
}
