using System.Linq.Expressions;
using AutoMapper;
using FluentAssertions;
using Microsoft.EntityFrameworkCore.Query;
using Moq;
using Streetcode.BLL.DTO.Team;
using Streetcode.BLL.Interfaces.Logging;
using Streetcode.BLL.MediatR.Team.GetById;
using Streetcode.DAL.Entities.Team;
using Streetcode.DAL.Repositories.Interfaces.Base;
using Streetcode.DAL.Repositories.Interfaces.Team;
using Xunit;

namespace Streetcode.XUnitTest.MediatR.Team.GetById;

public class GetByIdTeamHandlerTests
{
    private const int MemberId = 42;

    private readonly Mock<IRepositoryWrapper> _repositoryWrapperMock = new();
    private readonly Mock<ITeamRepository> _teamRepositoryMock = new();
    private readonly Mock<IMapper> _mapperMock = new();
    private readonly Mock<ILoggerService> _loggerMock = new();
    private readonly GetByIdTeamHandler _handler;

    private Expression<Func<TeamMember, bool>>? _capturedPredicate;
    private Func<IQueryable<TeamMember>, IIncludableQueryable<TeamMember, object>>? _capturedInclude;

    public GetByIdTeamHandlerTests()
    {
        _repositoryWrapperMock
            .Setup(wrapper => wrapper.TeamRepository)
            .Returns(_teamRepositoryMock.Object);

        _handler = new GetByIdTeamHandler(
            _repositoryWrapperMock.Object,
            _mapperMock.Object,
            _loggerMock.Object);
    }

    [Fact]
    public async Task Handle_MemberExists_ReturnsOkWithMappedMember()
    {
        // Arrange
        var member = new TeamMember { Id = MemberId, FirstName = "First", LastName = "Last" };
        var memberDto = new TeamMemberDTO { Id = MemberId, FirstName = "First", LastName = "Last" };

        SetupGetSingleOrDefaultAsync(member);
        _mapperMock
            .Setup(mapper => mapper.Map<TeamMemberDTO>(member))
            .Returns(memberDto);

        // Act
        var result = await _handler.Handle(new GetByIdTeamQuery(MemberId), CancellationToken.None);

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Value.Should().BeSameAs(memberDto);
        _loggerMock.Verify(
            logger => logger.LogError(It.IsAny<object>(), It.IsAny<string>()),
            Times.Never);
    }

    [Fact]
    public async Task Handle_MemberNotFound_ReturnsFailWithIdAndLogsError()
    {
        // Arrange
        var expectedError = $"Cannot find any team with corresponding id: {MemberId}";
        var query = new GetByIdTeamQuery(MemberId);

        SetupGetSingleOrDefaultAsync(null);

        // Act
        var result = await _handler.Handle(query, CancellationToken.None);

        // Assert
        result.IsFailed.Should().BeTrue();
        result.Errors.Should().ContainSingle()
            .Which.Message.Should().Be(expectedError);
        _loggerMock.Verify(logger => logger.LogError(query, expectedError), Times.Once);
        _mapperMock.Verify(
            mapper => mapper.Map<TeamMemberDTO>(It.IsAny<object>()),
            Times.Never);
    }

    [Fact]
    public async Task Handle_AnyRequest_SearchesMemberByRequestIdWithInclude()
    {
        // Arrange
        SetupGetSingleOrDefaultAsync(null);

        // Act
        await _handler.Handle(new GetByIdTeamQuery(MemberId), CancellationToken.None);

        // Assert
        _capturedPredicate.Should().NotBeNull();
        var matches = _capturedPredicate!.Compile();
        matches(new TeamMember { Id = MemberId }).Should().BeTrue();
        matches(new TeamMember { Id = MemberId + 1 }).Should().BeFalse();

        // Include() does nothing outside a real EF query, so only its presence is checked.
        _capturedInclude.Should().NotBeNull();
    }

    private void SetupGetSingleOrDefaultAsync(TeamMember? member)
    {
        // Moq expressions cannot omit optional parameters (CS0854), so both are explicit.
        _teamRepositoryMock
            .Setup(repository => repository.GetSingleOrDefaultAsync(
                It.IsAny<Expression<Func<TeamMember, bool>>>(),
                It.IsAny<Func<IQueryable<TeamMember>, IIncludableQueryable<TeamMember, object>>>()))
            .Callback((
                Expression<Func<TeamMember, bool>>? predicate,
                Func<IQueryable<TeamMember>, IIncludableQueryable<TeamMember, object>>? include) =>
            {
                _capturedPredicate = predicate;
                _capturedInclude = include;
            })
            .ReturnsAsync(member);
    }
}
