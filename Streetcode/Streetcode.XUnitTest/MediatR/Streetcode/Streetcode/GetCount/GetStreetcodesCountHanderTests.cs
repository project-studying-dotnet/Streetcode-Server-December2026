using FluentAssertions;
using Moq;
using Streetcode.BLL.MediatR.Streetcode.Streetcode.GetCount;
using Streetcode.DAL.Entities.Streetcode;
using Streetcode.DAL.Enums;
using Streetcode.DAL.Repositories.Interfaces.Base;
using Streetcode.DAL.Repositories.Interfaces.Streetcode;
using Streetcode.XUnitTest.Specifications;
using Xunit;

namespace Streetcode.XUnitTest.MediatR.Streetcode.Streetcode.GetCount;

public class GetStreetcodesCountHanderTests
{
    [Fact]
    public async Task Handle_StreetcodesExist_CountsOnlyPublished()
    {
        // Arrange
        var streetcodeRepositoryMock = new Mock<IStreetcodeRepository>();
        var repositoryWrapperMock = new Mock<IRepositoryWrapper>();
        var handler = new GetStreetcodesCountHander(repositoryWrapperMock.Object);

        repositoryWrapperMock
            .Setup(wrapper => wrapper.StreetcodeRepository)
            .Returns(streetcodeRepositoryMock.Object);
        streetcodeRepositoryMock.SetupRows(new List<StreetcodeContent>
        {
            new() { Id = 1, Status = StreetcodeStatus.Published },
            new() { Id = 2, Status = StreetcodeStatus.Draft },
            new() { Id = 3, Status = StreetcodeStatus.Published },
            new() { Id = 4, Status = StreetcodeStatus.Deleted },
        });

        // Act
        var result = await handler.Handle(new GetStreetcodesCountQuery(), CancellationToken.None);

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Value.Should().Be(2);
    }
}
