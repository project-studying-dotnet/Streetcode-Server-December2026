using Ardalis.Specification;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Streetcode.DAL.Entities.Streetcode;
using Streetcode.DAL.Persistence;
using Streetcode.DAL.Repositories.Realizations.Streetcode;
using Streetcode.DAL.Specifications.Streetcode;
using Xunit;

namespace Streetcode.XUnitTest.Repositories;

public class RepositoryBaseSpecificationTests : IDisposable
{
    private readonly StreetcodeDbContext _context;
    private readonly StreetcodeRepository _repository;

    public RepositoryBaseSpecificationTests()
    {
        var options = new DbContextOptionsBuilder<StreetcodeDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        _context = new StreetcodeDbContext(options);
        _repository = new StreetcodeRepository(_context);

        _context.AddRange(CreateStreetcode(1), CreateStreetcode(2), CreateStreetcode(3));
        _context.SaveChanges();
        _context.ChangeTracker.Clear();
    }

    [Fact]
    public async Task GetFirstOrDefaultBySpecAsync_ExistingId_ReturnsUntrackedStreetcode()
    {
        var result = await _repository.GetFirstOrDefaultBySpecAsync(new StreetcodeByIdSpec(2));

        result.Should().NotBeNull();
        result!.Id.Should().Be(2);
        _context.ChangeTracker.Entries().Should().BeEmpty();
    }

    [Fact]
    public async Task GetFirstOrDefaultBySpecAsync_MissingId_ReturnsNull()
    {
        var result = await _repository.GetFirstOrDefaultBySpecAsync(new StreetcodeByIdSpec(99));

        result.Should().BeNull();
    }

    [Fact]
    public async Task GetAllBySpecAsync_ExistingId_ReturnsOnlyMatchingStreetcode()
    {
        var result = await _repository.GetAllBySpecAsync(new StreetcodeByIdSpec(2));

        result.Should().ContainSingle().Which.Id.Should().Be(2);
    }

    [Theory]
    [InlineData(2, true)]
    [InlineData(99, false)]
    public async Task AnyBySpecAsync_ReturnsWhetherStreetcodeExists(int id, bool expected)
    {
        var result = await _repository.AnyBySpecAsync(new StreetcodeByIdSpec(id));

        result.Should().Be(expected);
    }

    [Theory]
    [InlineData(2, 1)]
    [InlineData(99, 0)]
    public async Task CountBySpecAsync_ReturnsNumberOfMatches(int id, int expected)
    {
        var result = await _repository.CountBySpecAsync(new StreetcodeByIdSpec(id));

        result.Should().Be(expected);
    }

    [Fact]
    public async Task CountAndAnyBySpecAsync_SpecificationWithPaging_IgnorePaging()
    {
        var specification = new SecondPageSpec();

        (await _repository.GetAllBySpecAsync(specification)).Should().BeEmpty();
        (await _repository.CountBySpecAsync(specification)).Should().Be(3);
        (await _repository.AnyBySpecAsync(specification)).Should().BeTrue();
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
            Title = $"Streetcode {id}",
            DateString = "1871",
            TransliterationUrl = $"streetcode-{id}",
        };
    }

    private class SecondPageSpec : Specification<StreetcodeContent>
    {
        public SecondPageSpec()
        {
            Query.OrderBy(streetcode => streetcode.Id).Skip(10).Take(10);
        }
    }
}
