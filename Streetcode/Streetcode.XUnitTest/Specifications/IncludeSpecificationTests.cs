using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Streetcode.DAL.Entities.Media.Images;
using Streetcode.DAL.Entities.Partners;
using Streetcode.DAL.Entities.Streetcode.TextContent;
using Streetcode.DAL.Persistence;
using Streetcode.DAL.Repositories.Realizations.Media.Images;
using Streetcode.DAL.Repositories.Realizations.Partners;
using Streetcode.DAL.Repositories.Realizations.Streetcode.TextContent;
using Streetcode.DAL.Specifications.Media;
using Streetcode.DAL.Specifications.Partners;
using Streetcode.DAL.Specifications.Streetcode;
using Xunit;

namespace Streetcode.XUnitTest.Specifications;

// Mocked repositories do not run Include, so these tests check on a database context that related records are loaded.
public class IncludeSpecificationTests : IDisposable
{
    private readonly StreetcodeDbContext _context;

    public IncludeSpecificationTests()
    {
        var options = new DbContextOptionsBuilder<StreetcodeDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        _context = new StreetcodeDbContext(options);
    }

    [Fact]
    public async Task ImageByIdSpec_ReturnsImageWithDetails()
    {
        // Arrange
        Save(new Image
        {
            Id = 1,
            BlobName = "image.png",
            MimeType = "image/png",
            ImageDetails = new ImageDetails { Alt = "Alt" },
        });

        // Act
        var image = await new ImageRepository(_context).GetFirstOrDefaultBySpecAsync(new ImageByIdSpec(1));

        // Assert
        image!.ImageDetails!.Alt.Should().Be("Alt");
    }

    [Fact]
    public async Task PartnerByIdSpec_ReturnsPartnerWithSourceLinks()
    {
        // Arrange
        Save(new Partner
        {
            Id = 1,
            Title = "Partner",
            PartnerSourceLinks = new List<PartnerSourceLink> { new() { TargetUrl = "https://example.com" } },
        });

        // Act
        var partner = await new PartnersRepository(_context).GetFirstOrDefaultBySpecAsync(new PartnerByIdSpec(1));

        // Assert
        partner!.PartnerSourceLinks.Should().ContainSingle()
            .Which.TargetUrl.Should().Be("https://example.com");
    }

    [Fact]
    public async Task RelatedTermByWordSpec_IgnoresCaseAndReturnsTerm()
    {
        // Arrange
        Save(new RelatedTerm
        {
            Id = 1,
            Word = "Word",
            Term = new Term { Id = 3, Title = "Term", Description = "Description" },
        });

        // Act
        var relatedTerm = await new RelatedTermRepository(_context)
            .GetFirstOrDefaultBySpecAsync(new RelatedTermByWordSpec("wORD"));

        // Assert
        relatedTerm!.Term!.Description.Should().Be("Description");
    }

    public void Dispose()
    {
        _context.Dispose();
        GC.SuppressFinalize(this);
    }

    private void Save(object entity)
    {
        _context.Add(entity);
        _context.SaveChanges();
        _context.ChangeTracker.Clear();
    }
}
