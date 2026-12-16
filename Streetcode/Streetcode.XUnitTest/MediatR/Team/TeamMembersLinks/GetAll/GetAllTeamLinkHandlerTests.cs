using System.Linq.Expressions;
using AutoMapper;
using FluentAssertions;
using Microsoft.EntityFrameworkCore.Query;
using Moq;
using Streetcode.BLL.DTO.Team;
using Streetcode.BLL.Interfaces.Logging;
using Streetcode.BLL.MediatR.Team.TeamMembersLinks.GetAll;
using Streetcode.DAL.Entities.Team;
using Streetcode.DAL.Repositories.Interfaces.Base;
using Streetcode.DAL.Repositories.Interfaces.Team;
using Xunit;

namespace Streetcode.XUnitTest.MediatR.Team.TeamMembersLinks.GetAll;

public class GetAllTeamLinkHandlerTests
{
    private readonly Mock<IRepositoryWrapper> _repositoryWrapperMock = new();
    private readonly Mock<ITeamLinkRepository> _teamLinkRepositoryMock = new();
    private readonly Mock<IMapper> _mapperMock = new();
    private readonly Mock<ILoggerService> _loggerMock = new();
    private readonly GetAllTeamLinkHandler _handler;

    public GetAllTeamLinkHandlerTests()
    {
        _repositoryWrapperMock
            .Setup(wrapper => wrapper.TeamLinkRepository)
            .Returns(_teamLinkRepositoryMock.Object);

        _handler = new GetAllTeamLinkHandler(
            _repositoryWrapperMock.Object,
            _mapperMock.Object,
            _loggerMock.Object);
    }

    [Fact]
    public async Task Handle_LinksExist_ReturnsOkWithMappedLinks()
    {
        // Arrange
        var links = new List<TeamMemberLink>
        {
            new() { Id = 1, TargetUrl = "https://example.com/first", TeamMemberId = 1 },
            new() { Id = 2, TargetUrl = "https://example.com/second", TeamMemberId = 2 },
        };
        var linkDtos = new List<TeamMemberLinkDTO>
        {
            new() { Id = 1, TargetUrl = "https://example.com/first", TeamMemberId = 1 },
            new() { Id = 2, TargetUrl = "https://example.com/second", TeamMemberId = 2 },
        };

        SetupGetAllAsync(links);
        SetupMapper(links, linkDtos);

        // Act
        var result = await _handler.Handle(new GetAllTeamLinkQuery(), CancellationToken.None);

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Value.Should().BeSameAs(linkDtos);
        VerifyNothingLogged();
    }

    [Fact]
    public async Task Handle_NoLinksInDatabase_ReturnsOkWithEmptyCollection()
    {
        // Arrange
        var links = new List<TeamMemberLink>();

        SetupGetAllAsync(links);
        SetupMapper(links, new List<TeamMemberLinkDTO>());

        // Act
        var result = await _handler.Handle(new GetAllTeamLinkQuery(), CancellationToken.None);

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Value.Should().BeEmpty();
        VerifyNothingLogged();
    }

    [Fact]
    public async Task Handle_RepositoryReturnsNull_ReturnsFailAndLogsError()
    {
        // Arrange
        const string expectedError = "Cannot find any team links";
        var query = new GetAllTeamLinkQuery();

        SetupGetAllAsync(null);

        // Act
        var result = await _handler.Handle(query, CancellationToken.None);

        // Assert
        result.IsFailed.Should().BeTrue();
        result.Errors.Should().ContainSingle()
            .Which.Message.Should().Be(expectedError);
        _loggerMock.Verify(logger => logger.LogError(query, expectedError), Times.Once);
        _mapperMock.Verify(
            mapper => mapper.Map<IEnumerable<TeamMemberLinkDTO>>(It.IsAny<object>()),
            Times.Never);
    }

    [Fact]
    public async Task Handle_AnyRequest_RequestsAllLinksWithoutFilter()
    {
        // Arrange
        SetupGetAllAsync(new List<TeamMemberLink>());

        // Act
        await _handler.Handle(new GetAllTeamLinkQuery(), CancellationToken.None);

        // Assert
        _teamLinkRepositoryMock.Verify(repository => repository.GetAllAsync(null, null), Times.Once);
    }

    private void SetupGetAllAsync(IEnumerable<TeamMemberLink>? links)
    {
        // Moq expressions cannot omit optional parameters (CS0854), so both are explicit.
        _teamLinkRepositoryMock
            .Setup(repository => repository.GetAllAsync(
                It.IsAny<Expression<Func<TeamMemberLink, bool>>>(),
                It.IsAny<Func<IQueryable<TeamMemberLink>, IIncludableQueryable<TeamMemberLink, object>>>()))
            .ReturnsAsync(links!);
    }

    private void SetupMapper(IEnumerable<TeamMemberLink> links, IEnumerable<TeamMemberLinkDTO> linkDtos)
    {
        _mapperMock
            .Setup(mapper => mapper.Map<IEnumerable<TeamMemberLinkDTO>>(links))
            .Returns(linkDtos);
    }

    private void VerifyNothingLogged()
    {
        _loggerMock.Verify(
            logger => logger.LogError(It.IsAny<object>(), It.IsAny<string>()),
            Times.Never);
    }
}
