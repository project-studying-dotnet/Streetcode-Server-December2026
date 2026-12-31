using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Streetcode.DAL.Persistence;
using Xunit;

namespace Streetcode.XUnitTest.Persistence;

public class StreetcodeDbContextTests
{
    // If the model differs from the last migration, EF Core refuses to apply any migrations at startup.
    [Fact]
    public void Model_ComparedWithLastMigration_HasNoPendingChanges()
    {
        // Arrange
        var options = new DbContextOptionsBuilder<StreetcodeDbContext>()
            .UseSqlServer("Server=not-used")
            .Options;
        using var context = new StreetcodeDbContext(options);

        // Act
        var hasPendingChanges = context.Database.HasPendingModelChanges();

        // Assert
        hasPendingChanges.Should().BeFalse();
    }
}
