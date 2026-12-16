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

namespace Streetcode.XUnitTest.MediatR.Team.GetAll;

public class GetAllTeamHandlerTests
{
    private readonly Mock<IRepositoryWrapper> _repositoryWrapperMock = new();
    private readonly Mock<ITeamRepository> _teamRepositoryMock = new();
    private readonly Mock<IMapper> _mapperMock = new();
    private readonly Mock<ILoggerService> _loggerMock = new();
    private readonly GetAllTeamHandler _handler;

    private Expression<Func<TeamMember, bool>>? _capturedPredicate;
    private Func<IQueryable<TeamMember>, IIncludableQueryable<TeamMember, object>>? _capturedInclude;

    public GetAllTeamHandlerTests()
    {
        _repositoryWrapperMock
            .Setup(wrapper => wrapper.TeamRepository)
            .Returns(_teamRepositoryMock.Object);

        _handler = new GetAllTeamHandler(
            _repositoryWrapperMock.Object,
            _mapperMock.Object,
            _loggerMock.Object);
    }

    [Fact]
    public async Task Handle_TeamExists_ReturnsOkWithMappedTeam()
    {
        // Arrange
        var team = new List<TeamMember> { new() { Id = 1, IsMain = true }, new() { Id = 2, IsMain = false } };
        var teamDtos = new List<TeamMemberDTO> { new() { Id = 1, IsMain = true }, new() { Id = 2, IsMain = false } };

        SetupGetAllAsync(team);
        SetupMapper(team, teamDtos);

        // Act
        var result = await _handler.Handle(new GetAllTeamQuery(), CancellationToken.None);

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Value.Should().BeSameAs(teamDtos);
        VerifyNothingLogged();
    }

    [Fact]
    public async Task Handle_NoTeamInDatabase_ReturnsOkWithEmptyCollection()
    {
        // Arrange
        var team = new List<TeamMember>();

        SetupGetAllAsync(team);
        SetupMapper(team, new List<TeamMemberDTO>());

        // Act
        var result = await _handler.Handle(new GetAllTeamQuery(), CancellationToken.None);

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
        var query = new GetAllTeamQuery();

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
    public async Task Handle_AnyRequest_RequestsMainAndNotMainMembers()
    {
        // Arrange
        var mainMember = new TeamMember { Id = 1, IsMain = true };
        var otherMember = new TeamMember { Id = 2, IsMain = false };

        SetupGetAllAsync(new List<TeamMember>());

        // Act
        await _handler.Handle(new GetAllTeamQuery(), CancellationToken.None);

        // Assert
        _capturedPredicate.Should().BeNull();

        // Include() itself does nothing outside a real EF query, but a filter would be applied.
        _capturedInclude.Should().NotBeNull();
        var selected = _capturedInclude!(new[] { mainMember, otherMember }.AsQueryable()).ToList();
        selected.Should().Equal(mainMember, otherMember);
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
            {
                _capturedPredicate = predicate;
                _capturedInclude = include;
            })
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
