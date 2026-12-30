using AutoMapper;
using FluentAssertions;
using Moq;
using Streetcode.BLL.DTO.Streetcode;
using Streetcode.BLL.Interfaces.Logging;
using Streetcode.BLL.MediatR.Streetcode.Streetcode.GetAllMainPage;
using Streetcode.BLL.MediatR.Streetcode.Streetcode.GetAllStreetcodesMainPage;
using Streetcode.DAL.Entities.Streetcode;
using Streetcode.DAL.Enums;
using Streetcode.DAL.Repositories.Interfaces.Base;
using Streetcode.DAL.Repositories.Interfaces.Streetcode;
using Streetcode.XUnitTest.Specifications;
using Xunit;

namespace Streetcode.XUnitTest.MediatR.Streetcode.Streetcode.GetAllMainPage;

public class GetAllStreetcodesMainPageHandlerTests
{
    private readonly Mock<IRepositoryWrapper> _repositoryWrapperMock = new();
    private readonly Mock<IStreetcodeRepository> _streetcodeRepositoryMock = new();
    private readonly Mock<IMapper> _mapperMock = new();
    private readonly Mock<ILoggerService> _loggerMock = new();
    private readonly GetAllStreetcodesMainPageHandler _handler;

    public GetAllStreetcodesMainPageHandlerTests()
    {
        _repositoryWrapperMock
            .Setup(wrapper => wrapper.StreetcodeRepository)
            .Returns(_streetcodeRepositoryMock.Object);
        _mapperMock
            .Setup(mapper => mapper.Map<IEnumerable<StreetcodeMainPageDTO>>(It.IsAny<IEnumerable<StreetcodeContent>>()))
            .Returns((object source) => ((IEnumerable<StreetcodeContent>)source)
                .Select(streetcode => new StreetcodeMainPageDTO { Id = streetcode.Id }));

        _handler = new GetAllStreetcodesMainPageHandler(
            _repositoryWrapperMock.Object,
            _mapperMock.Object,
            _loggerMock.Object);
    }

    [Fact]
    public async Task Handle_StreetcodesExist_ReturnsOnlyPublished()
    {
        // Arrange
        _streetcodeRepositoryMock.SetupRows(new List<StreetcodeContent>
        {
            new() { Id = 1, Status = StreetcodeStatus.Published },
            new() { Id = 2, Status = StreetcodeStatus.Draft },
            new() { Id = 3, Status = StreetcodeStatus.Deleted },
        });

        // Act
        var result = await _handler.Handle(new GetAllStreetcodesMainPageQuery(), CancellationToken.None);

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Value.Select(streetcode => streetcode.Id).Should().Equal(1);
    }

    [Fact]
    public async Task Handle_RepositoryReturnsNull_ReturnsFailAndLogsError()
    {
        // Arrange
        const string expectedError = "No streetcodes exist now";
        var query = new GetAllStreetcodesMainPageQuery();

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
