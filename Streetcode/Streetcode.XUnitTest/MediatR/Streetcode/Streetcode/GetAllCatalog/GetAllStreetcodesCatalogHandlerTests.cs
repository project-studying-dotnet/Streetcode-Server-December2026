using AutoMapper;
using FluentAssertions;
using Moq;
using Streetcode.BLL.DTO.Streetcode.RelatedFigure;
using Streetcode.BLL.Interfaces.Logging;
using Streetcode.BLL.MediatR.Streetcode.Streetcode.GetAllCatalog;
using Streetcode.DAL.Entities.Streetcode;
using Streetcode.DAL.Enums;
using Streetcode.DAL.Repositories.Interfaces.Base;
using Streetcode.DAL.Repositories.Interfaces.Streetcode;
using Streetcode.XUnitTest.Specifications;
using Xunit;

namespace Streetcode.XUnitTest.MediatR.Streetcode.Streetcode.GetAllCatalog;

public class GetAllStreetcodesCatalogHandlerTests
{
    private readonly Mock<IRepositoryWrapper> _repositoryWrapperMock = new();
    private readonly Mock<IStreetcodeRepository> _streetcodeRepositoryMock = new();
    private readonly Mock<IMapper> _mapperMock = new();
    private readonly Mock<ILoggerService> _loggerMock = new();
    private readonly GetAllStreetcodesCatalogHandler _handler;

    public GetAllStreetcodesCatalogHandlerTests()
    {
        _repositoryWrapperMock
            .Setup(wrapper => wrapper.StreetcodeRepository)
            .Returns(_streetcodeRepositoryMock.Object);
        _mapperMock
            .Setup(mapper => mapper.Map<IEnumerable<RelatedFigureDTO>>(It.IsAny<IEnumerable<StreetcodeContent>>()))
            .Returns((object source) => ((IEnumerable<StreetcodeContent>)source)
                .Select(streetcode => new RelatedFigureDTO { Id = streetcode.Id }));

        _handler = new GetAllStreetcodesCatalogHandler(
            _repositoryWrapperMock.Object,
            _mapperMock.Object,
            _loggerMock.Object);
    }

    [Theory]
    [InlineData(1, new[] { 1, 3 })]
    [InlineData(2, new[] { 4, 6 })]
    [InlineData(3, new[] { 7 })]
    [InlineData(4, new int[0])]
    public async Task Handle_PageRequested_ReturnsOnlyPublishedStreetcodesOfPage(int page, int[] expectedIds)
    {
        // Arrange
        _streetcodeRepositoryMock.SetupRows(new List<StreetcodeContent>
        {
            new() { Id = 7, Status = StreetcodeStatus.Published },
            new() { Id = 1, Status = StreetcodeStatus.Published },
            new() { Id = 2, Status = StreetcodeStatus.Draft },
            new() { Id = 3, Status = StreetcodeStatus.Published },
            new() { Id = 4, Status = StreetcodeStatus.Published },
            new() { Id = 5, Status = StreetcodeStatus.Deleted },
            new() { Id = 6, Status = StreetcodeStatus.Published },
        });

        // Act
        var result = await _handler.Handle(new GetAllStreetcodesCatalogQuery(page, 2), CancellationToken.None);

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Value.Select(streetcode => streetcode.Id).Should().Equal(expectedIds);
    }

    [Fact]
    public async Task Handle_RepositoryReturnsNull_ReturnsFailAndLogsError()
    {
        // Arrange
        const string expectedError = "Cannot find any subtitles";
        var query = new GetAllStreetcodesCatalogQuery(1, 2);

        _streetcodeRepositoryMock.SetupRows<IStreetcodeRepository, StreetcodeContent>(null);

        // Act
        var result = await _handler.Handle(query, CancellationToken.None);

        // Assert
        result.IsFailed.Should().BeTrue();
        result.Errors.Should().ContainSingle()
            .Which.Message.Should().Be(expectedError);
        _loggerMock.Verify(logger => logger.LogError(query, expectedError), Times.Once);
    }
}
