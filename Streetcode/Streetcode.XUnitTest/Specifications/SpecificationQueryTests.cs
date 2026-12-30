using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Streetcode.DAL.Entities.Media.Images;
using Streetcode.DAL.Entities.News;
using Streetcode.DAL.Entities.Streetcode.TextContent;
using Streetcode.DAL.Entities.Timeline;
using Streetcode.DAL.Persistence;
using Streetcode.DAL.Repositories.Realizations.Newss;
using Streetcode.DAL.Repositories.Realizations.Streetcode.TextContent;
using Streetcode.DAL.Repositories.Realizations.Timeline;
using Streetcode.DAL.Specifications.Newss;
using Streetcode.DAL.Specifications.Streetcode;
using Streetcode.DAL.Specifications.Timeline;
using Xunit;

namespace Streetcode.XUnitTest.Specifications;

// Mocked repositories do not run Include and OrderBy, so these tests run the specifications on a database context.
public class SpecificationQueryTests : IDisposable
{
    private const int StreetcodeId = 1;

    private readonly StreetcodeDbContext _context;

    public SpecificationQueryTests()
    {
        var options = new DbContextOptionsBuilder<StreetcodeDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        _context = new StreetcodeDbContext(options);
    }

    [Fact]
    public async Task NewsSortedByDateSpec_ReturnsNewestNewsFirstWithImages()
    {
        // Arrange
        Save(
            CreateNews(1, new DateTime(2026, 12, 2)),
            CreateNews(2, new DateTime(2026, 12, 3)),
            CreateNews(3, new DateTime(2026, 12, 1)));

        // Act
        var result = await new NewsRepository(_context).GetAllBySpecAsync(new NewsSortedByDateSpec());

        // Assert
        result.Select(news => news.Id).Should().Equal(2, 1, 3);
        result.Should().OnlyContain(news => news.Image != null);
    }

    [Fact]
    public async Task TimelineItemsByStreetcodeIdSpec_ReturnsItemsOfStreetcodeWithContexts()
    {
        // Arrange
        Save(CreateTimelineItem(1, StreetcodeId), CreateTimelineItem(2, StreetcodeId + 1));

        // Act
        var result = await new TimelineRepository(_context)
            .GetAllBySpecAsync(new TimelineItemsByStreetcodeIdSpec(StreetcodeId));

        // Assert
        var item = result.Should().ContainSingle().Subject;
        item.Id.Should().Be(1);
        item.HistoricalContextTimelines.Should().ContainSingle()
            .Which.HistoricalContext!.Title.Should().Be("Context 1");
    }

    [Fact]
    public async Task FactsByStreetcodeIdSpec_ReturnsFactsOfStreetcodeByIndexWithImageDetails()
    {
        // Arrange
        Save(
            CreateFact(1, StreetcodeId, index: 2),
            CreateFact(2, StreetcodeId, index: 1),
            CreateFact(3, StreetcodeId + 1, index: 1));

        // Act
        var result = await new FactRepository(_context)
            .GetAllBySpecAsync(new FactsByStreetcodeIdSpec(StreetcodeId));

        // Assert
        result.Select(fact => fact.Id).Should().Equal(2, 1);
        result.Select(fact => fact.Image!.ImageDetails!.Alt).Should().Equal("Alt 2", "Alt 1");
    }

    public void Dispose()
    {
        _context.Dispose();
        GC.SuppressFinalize(this);
    }

    private static Image CreateImage(int id)
    {
        return new Image
        {
            Id = id,
            BlobName = $"image-{id}.png",
            MimeType = "image/png",
            ImageDetails = new ImageDetails { Id = id, Alt = $"Alt {id}" },
        };
    }

    private static News CreateNews(int id, DateTime creationDate)
    {
        return new News
        {
            Id = id,
            Title = $"News {id}",
            Text = "Text",
            URL = $"news-{id}",
            CreationDate = creationDate,
            Image = CreateImage(id),
        };
    }

    private static TimelineItem CreateTimelineItem(int id, int streetcodeId)
    {
        return new TimelineItem
        {
            Id = id,
            Title = $"Item {id}",
            StreetcodeId = streetcodeId,
            HistoricalContextTimelines = new List<HistoricalContextTimeline>
            {
                new() { HistoricalContext = new HistoricalContext { Id = id, Title = $"Context {id}" } },
            },
        };
    }

    private static Fact CreateFact(int id, int streetcodeId, int index)
    {
        return new Fact
        {
            Id = id,
            Title = $"Fact {id}",
            FactContent = "Content",
            Index = index,
            StreetcodeId = streetcodeId,
            Image = CreateImage(id),
        };
    }

    private void Save(params object[] entities)
    {
        _context.AddRange(entities);
        _context.SaveChanges();
        _context.ChangeTracker.Clear();
    }
}
