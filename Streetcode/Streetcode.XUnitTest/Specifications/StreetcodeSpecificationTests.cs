using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Streetcode.DAL.Entities.AdditionalContent;
using Streetcode.DAL.Entities.Media.Images;
using Streetcode.DAL.Entities.Streetcode;
using Streetcode.DAL.Entities.Streetcode.TextContent;
using Streetcode.DAL.Enums;
using Streetcode.DAL.Persistence;
using Streetcode.DAL.Repositories.Realizations.Base;
using Streetcode.DAL.Specifications.Streetcode;
using Xunit;

namespace Streetcode.XUnitTest.Specifications;

// Mocked repositories do not run Include, so these tests run the specifications on a database context.
public class StreetcodeSpecificationTests : IDisposable
{
    private readonly StreetcodeDbContext _context;
    private readonly RepositoryWrapper _repositories;

    public StreetcodeSpecificationTests()
    {
        var options = new DbContextOptionsBuilder<StreetcodeDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        _context = new StreetcodeDbContext(options);
        _repositories = new RepositoryWrapper(_context);

        _context.AddRange(CreateStreetcode(1), CreateStreetcode(2), CreateStreetcode(3));
        _context.SaveChanges();
        _context.ChangeTracker.Clear();
    }

    [Theory]
    [InlineData(1, 2, new[] { 1, 2 })]
    [InlineData(2, 2, new[] { 3 })]
    [InlineData(0, 2, new[] { 1, 2 })]
    [InlineData(1, 0, new int[0])]
    [InlineData(1, -1, new int[0])]
    [InlineData(-1, -1, new int[0])]
    public async Task StreetcodesCatalogPageSpec_ReturnsRequestedPage(int page, int count, int[] expectedIds)
    {
        var result = await _repositories.StreetcodeRepository
            .GetAllBySpecAsync(new StreetcodesCatalogPageSpec(page, count));

        result.Select(streetcode => streetcode.Id).Should().Equal(expectedIds);
    }

    [Fact]
    public async Task RelatedFiguresByTagIdSpec_ReturnsImagesAndTags()
    {
        var result = await _repositories.StreetcodeRepository
            .GetAllBySpecAsync(new RelatedFiguresByTagIdSpec(2));

        var figure = result.Should().ContainSingle().Subject;
        figure.Images.Should().ContainSingle();
        figure.Tags.Should().ContainSingle();
    }

    [Fact]
    public async Task RelatedFiguresByIdsSpec_ReturnsImagesWithDetailsAndTags()
    {
        var ids = _repositories.StreetcodeRepository
            .FindAll(streetcode => streetcode.Id == 2)
            .Select(streetcode => streetcode.Id);

        var result = await _repositories.StreetcodeRepository
            .GetAllBySpecAsync(new RelatedFiguresByIdsSpec(ids));

        var figure = result.Should().ContainSingle().Subject;
        figure.Images.Should().ContainSingle().Which.ImageDetails!.Alt.Should().Be("Alt 2");
        figure.Tags.Should().ContainSingle();
    }

    [Fact]
    public async Task MainPageStreetcodesSpec_ReturnsTextAndImages()
    {
        var result = await _repositories.StreetcodeRepository
            .GetAllBySpecAsync(new MainPageStreetcodesSpec());

        result.Should().HaveCount(3);
        result.Should().OnlyContain(streetcode => streetcode.Text != null && streetcode.Images.Count == 1);
    }

    [Fact]
    public async Task StreetcodeTagsByStreetcodeIdSpec_ReturnsTag()
    {
        var result = await _repositories.StreetcodeTagIndexRepository
            .GetAllBySpecAsync(new StreetcodeTagsByStreetcodeIdSpec(2));

        result.Should().ContainSingle().Which.Tag!.Title.Should().Be("Tag 2");
    }

    public void Dispose()
    {
        _context.Dispose();
        GC.SuppressFinalize(this);
    }

    private static StreetcodeContent CreateStreetcode(int id)
    {
        return new StreetcodeContent
        {
            Id = id,
            Index = id,
            Status = StreetcodeStatus.Published,
            Title = $"Streetcode {id}",
            DateString = "1871",
            TransliterationUrl = $"streetcode-{id}",
            Text = new Text { Title = "Text", TextContent = "Content" },
            Images = new List<Image>
            {
                new() { BlobName = "image.png", MimeType = "image/png", ImageDetails = new ImageDetails { Alt = $"Alt {id}" } },
            },
            StreetcodeTagIndices = new List<StreetcodeTagIndex>
            {
                new() { Tag = new Tag { Id = id, Title = $"Tag {id}" } },
            },
        };
    }
}
