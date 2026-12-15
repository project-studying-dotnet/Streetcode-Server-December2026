using System.Linq.Expressions;
using AutoMapper;
using FluentAssertions;
using Microsoft.EntityFrameworkCore.Query;
using Moq;
using Streetcode.BLL.DTO.Team;
using Streetcode.BLL.Interfaces.Logging;
using Streetcode.BLL.MediatR.Team.GetAll;
using Streetcode.DAL.Entities.Team;
using Streetcode.DAL.Repositories.Interfaces.Base;
using Streetcode.DAL.Repositories.Interfaces.Team;
using Xunit;

namespace Streetcode.XUnitTest.MediatR.Team.GetAllMain;

public class GetAllMainTeamHandlerTests
{
    private readonly Mock<IRepositoryWrapper> _repositoryWrapperMock = new();
    private readonly Mock<ITeamRepository> _teamRepositoryMock = new();
    private readonly Mock<IMapper> _mapperMock = new();
    private readonly Mock<ILoggerService> _loggerMock = new();
    private readonly GetAllMainTeamHandler _handler;

    private Func<IQueryable<TeamMember>, IIncludableQueryable<TeamMember, object>>? _capturedInclude;

    public GetAllMainTeamHandlerTests()
    {
        _repositoryWrapperMock
            .Setup(wrapper => wrapper.TeamRepository)
            .Returns(_teamRepositoryMock.Object);

        _handler = new GetAllMainTeamHandler(
            _repositoryWrapperMock.Object,
            _mapperMock.Object,
            _loggerMock.Object);
    }

    [Fact]
    public async Task Handle_MainMembersExist_ReturnsOkWithMappedTeam()
    {
        // Arrange
        var team = new List<TeamMember> { new() { Id = 1, IsMain = true }, new() { Id = 2, IsMain = true } };
        var teamDtos = new List<TeamMemberDTO> { new() { Id = 1, IsMain = true }, new() { Id = 2, IsMain = true } };

        SetupGetAllAsync(team);
        SetupMapper(team, teamDtos);

        // Act
        var result = await _handler.Handle(new GetAllMainTeamQuery(), CancellationToken.None);

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Value.Should().BeSameAs(teamDtos);
        VerifyNothingLogged();
    }

    [Fact]
    public async Task Handle_NoMainMembersInDatabase_ReturnsOkWithEmptyCollection()
    {
        // Arrange
        var team = new List<TeamMember>();

        SetupGetAllAsync(team);
        SetupMapper(team, new List<TeamMemberDTO>());

        // Act
        var result = await _handler.Handle(new GetAllMainTeamQuery(), CancellationToken.None);

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Value.Should().BeEmpty();
        VerifyNothingLogged();
    }

    [Fact]
    public async Task Handle_RepositoryReturnsNull_ReturnsFailAndLogsError()
    {
        // Arrange
        const string expectedError = "Cannot find any team";
        var query = new GetAllMainTeamQuery();

        SetupGetAllAsync(null);

        // Act
        var result = await _handler.Handle(query, CancellationToken.None);

        // Assert
        result.IsFailed.Should().BeTrue();
        result.Errors.Should().ContainSingle()
            .Which.Message.Should().Be(expectedError);
        _loggerMock.Verify(logger => logger.LogError(query, expectedError), Times.Once);
        _mapperMock.Verify(
            mapper => mapper.Map<IEnumerable<TeamMemberDTO>>(It.IsAny<object>()),
            Times.Never);
    }

    [Fact]
    public async Task Handle_AnyRequest_RequestsOnlyMainMembers()
    {
        // Arrange
        var mainMember = new TeamMember { Id = 1, IsMain = true };
        var otherMember = new TeamMember { Id = 2, IsMain = false };

        SetupGetAllAsync(new List<TeamMember>());

        // Act
        await _handler.Handle(new GetAllMainTeamQuery(), CancellationToken.None);

        // Assert
        // The handler filters by IsMain inside the include delegate, so the delegate is executed.
        _capturedInclude.Should().NotBeNull();
        var selected = _capturedInclude!(new[] { mainMember, otherMember }.AsQueryable()).ToList();
        selected.Should().Equal(mainMember);
    }

    private void SetupGetAllAsync(IEnumerable<TeamMember>? team)
    {
        // Moq expressions cannot omit optional parameters (CS0854), so both are explicit.
        _teamRepositoryMock
            .Setup(repository => repository.GetAllAsync(
                It.IsAny<Expression<Func<TeamMember, bool>>>(),
                It.IsAny<Func<IQueryable<TeamMember>, IIncludableQueryable<TeamMember, object>>>()))
            .Callback((
                Expression<Func<TeamMember, bool>>? predicate,
                Func<IQueryable<TeamMember>, IIncludableQueryable<TeamMember, object>>? include) =>
                _capturedInclude = include)
            .ReturnsAsync(team!);
    }

    private void SetupMapper(IEnumerable<TeamMember> team, IEnumerable<TeamMemberDTO> teamDtos)
    {
        _mapperMock
            .Setup(mapper => mapper.Map<IEnumerable<TeamMemberDTO>>(team))
            .Returns(teamDtos);
    }

    private void VerifyNothingLogged()
    {
        _loggerMock.Verify(
            logger => logger.LogError(It.IsAny<object>(), It.IsAny<string>()),
            Times.Never);
    }
}
