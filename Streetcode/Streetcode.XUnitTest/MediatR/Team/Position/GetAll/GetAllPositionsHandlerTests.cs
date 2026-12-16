using System.Linq.Expressions;
using AutoMapper;
using FluentAssertions;
using Microsoft.EntityFrameworkCore.Query;
using Moq;
using Streetcode.BLL.DTO.Team;
using Streetcode.BLL.Interfaces.Logging;
using Streetcode.BLL.MediatR.Team.Position.GetAll;
using Streetcode.DAL.Entities.Team;
using Streetcode.DAL.Repositories.Interfaces.Base;
using Streetcode.DAL.Repositories.Interfaces.Team;
using Xunit;

namespace Streetcode.XUnitTest.MediatR.Team.Position.GetAll;

public class GetAllPositionsHandlerTests
{
    private readonly Mock<IRepositoryWrapper> _repositoryWrapperMock = new();
    private readonly Mock<IPositionRepository> _positionRepositoryMock = new();
    private readonly Mock<IMapper> _mapperMock = new();
    private readonly Mock<ILoggerService> _loggerMock = new();
    private readonly GetAllPositionsHandler _handler;

    public GetAllPositionsHandlerTests()
    {
        _repositoryWrapperMock
            .Setup(wrapper => wrapper.PositionRepository)
            .Returns(_positionRepositoryMock.Object);

        _handler = new GetAllPositionsHandler(
            _repositoryWrapperMock.Object,
            _mapperMock.Object,
            _loggerMock.Object);
    }

    [Fact]
    public async Task Handle_PositionsExist_ReturnsOkWithMappedPositions()
    {
        // Arrange
        var positions = new List<Positions>
        {
            new() { Id = 1, Position = "Developer" },
            new() { Id = 2, Position = "Designer" },
        };
        var positionDtos = new List<PositionDTO>
        {
            new() { Id = 1, Position = "Developer" },
            new() { Id = 2, Position = "Designer" },
        };

        SetupGetAllAsync(positions);
        SetupMapper(positions, positionDtos);

        // Act
        var result = await _handler.Handle(new GetAllPositionsQuery(), CancellationToken.None);

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Value.Should().BeSameAs(positionDtos);
        VerifyNothingLogged();
    }

    [Fact]
    public async Task Handle_NoPositionsInDatabase_ReturnsOkWithEmptyCollection()
    {
        // Arrange
        var positions = new List<Positions>();

        SetupGetAllAsync(positions);
        SetupMapper(positions, new List<PositionDTO>());

        // Act
        var result = await _handler.Handle(new GetAllPositionsQuery(), CancellationToken.None);

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Value.Should().BeEmpty();
        VerifyNothingLogged();
    }

    [Fact]
    public async Task Handle_RepositoryReturnsNull_ReturnsFailAndLogsError()
    {
        // Arrange
        const string expectedError = "Cannot find any positions";
        var query = new GetAllPositionsQuery();

        SetupGetAllAsync(null);

        // Act
        var result = await _handler.Handle(query, CancellationToken.None);

        // Assert
        result.IsFailed.Should().BeTrue();
        result.Errors.Should().ContainSingle()
            .Which.Message.Should().Be(expectedError);
        _loggerMock.Verify(logger => logger.LogError(query, expectedError), Times.Once);
        _mapperMock.Verify(
            mapper => mapper.Map<IEnumerable<PositionDTO>>(It.IsAny<object>()),
            Times.Never);
    }

    [Fact]
    public async Task Handle_AnyRequest_RequestsAllPositionsWithoutFilter()
    {
        // Arrange
        SetupGetAllAsync(new List<Positions>());

        // Act
        await _handler.Handle(new GetAllPositionsQuery(), CancellationToken.None);

        // Assert
        _positionRepositoryMock.Verify(repository => repository.GetAllAsync(null, null), Times.Once);
    }

    private void SetupGetAllAsync(IEnumerable<Positions>? positions)
    {
        // Moq expressions cannot omit optional parameters (CS0854), so both are explicit.
        _positionRepositoryMock
            .Setup(repository => repository.GetAllAsync(
                It.IsAny<Expression<Func<Positions, bool>>>(),
                It.IsAny<Func<IQueryable<Positions>, IIncludableQueryable<Positions, object>>>()))
            .ReturnsAsync(positions!);
    }

    private void SetupMapper(IEnumerable<Positions> positions, IEnumerable<PositionDTO> positionDtos)
    {
        _mapperMock
            .Setup(mapper => mapper.Map<IEnumerable<PositionDTO>>(positions))
            .Returns(positionDtos);
    }

    private void VerifyNothingLogged()
    {
        _loggerMock.Verify(
            logger => logger.LogError(It.IsAny<object>(), It.IsAny<string>()),
            Times.Never);
    }
}
