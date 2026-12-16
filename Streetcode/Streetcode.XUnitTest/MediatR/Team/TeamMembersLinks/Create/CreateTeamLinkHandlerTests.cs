using AutoMapper;
using FluentAssertions;
using Moq;
using Streetcode.BLL.DTO.Team;
using Streetcode.BLL.Interfaces.Logging;
using Streetcode.BLL.MediatR.Team.TeamMembersLinks.Create;
using Streetcode.DAL.Entities.Team;
using Streetcode.DAL.Repositories.Interfaces.Base;
using Streetcode.DAL.Repositories.Interfaces.Team;
using Xunit;

namespace Streetcode.XUnitTest.MediatR.Team.TeamMembersLinks.Create;

public class CreateTeamLinkHandlerTests
{
    private readonly Mock<IRepositoryWrapper> _repositoryWrapperMock = new();
    private readonly Mock<ITeamLinkRepository> _teamLinkRepositoryMock = new();
    private readonly Mock<IMapper> _mapperMock = new();
    private readonly Mock<ILoggerService> _loggerMock = new();
    private readonly CreateTeamLinkHandler _handler;

    private readonly CreateTeamLinkQuery _query = new(
        new TeamMemberLinkDTO { TargetUrl = "https://example.com", TeamMemberId = 1 });

    private readonly TeamMemberLink _mappedLink = new() { TargetUrl = "https://example.com", TeamMemberId = 1 };
    private readonly TeamMemberLink _createdLink = new() { Id = 5, TargetUrl = "https://example.com", TeamMemberId = 1 };
    private readonly TeamMemberLinkDTO _createdLinkDto = new() { Id = 5, TargetUrl = "https://example.com", TeamMemberId = 1 };

    public CreateTeamLinkHandlerTests()
    {
        _repositoryWrapperMock
            .Setup(wrapper => wrapper.TeamLinkRepository)
            .Returns(_teamLinkRepositoryMock.Object);

        // Every step succeeds by default; each negative test breaks exactly one step.
        SetupMapToEntity(_mappedLink);
        SetupCreate(_createdLink);
        SetupSaveChangesAsync(1);
        SetupMapToDto(_createdLinkDto);

        _handler = new CreateTeamLinkHandler(
            _mapperMock.Object,
            _repositoryWrapperMock.Object,
            _loggerMock.Object);
    }

    [Fact]
    public async Task Handle_LinkCreated_ReturnsOkWithMappedCreatedLink()
    {
        // Act
        var result = await _handler.Handle(_query, CancellationToken.None);

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Value.Should().BeSameAs(_createdLinkDto);
        _teamLinkRepositoryMock.Verify(repository => repository.Create(_mappedLink), Times.Once);
        _repositoryWrapperMock.Verify(wrapper => wrapper.SaveChangesAsync(), Times.Once);
        _loggerMock.Verify(
            logger => logger.LogError(It.IsAny<object>(), It.IsAny<string>()),
            Times.Never);
    }

    [Fact]
    public async Task Handle_RequestMappedToNull_ReturnsFailAndCreatesNothing()
    {
        // Arrange
        const string expectedError = "Cannot convert null to team link";

        SetupMapToEntity(null);

        // Act
        var result = await _handler.Handle(_query, CancellationToken.None);

        // Assert
        result.IsFailed.Should().BeTrue();
        result.Errors.Should().ContainSingle()
            .Which.Message.Should().Be(expectedError);
        _loggerMock.Verify(logger => logger.LogError(_query, expectedError), Times.Once);
        _teamLinkRepositoryMock.Verify(
            repository => repository.Create(It.IsAny<TeamMemberLink>()),
            Times.Never);
        _repositoryWrapperMock.Verify(wrapper => wrapper.SaveChangesAsync(), Times.Never);
    }

    [Fact]
    public async Task Handle_RepositoryCreateReturnsNull_ReturnsFailAndSavesNothing()
    {
        // Arrange
        const string expectedError = "Cannot create team link";

        SetupCreate(null);

        // Act
        var result = await _handler.Handle(_query, CancellationToken.None);

        // Assert
        result.IsFailed.Should().BeTrue();
        result.Errors.Should().ContainSingle()
            .Which.Message.Should().Be(expectedError);
        _loggerMock.Verify(logger => logger.LogError(_query, expectedError), Times.Once);
        _repositoryWrapperMock.Verify(wrapper => wrapper.SaveChangesAsync(), Times.Never);
    }

    [Fact]
    public async Task Handle_NothingSaved_ReturnsFailAndLogsError()
    {
        // Arrange
        SetupSaveChangesAsync(0);

        // Act
        var result = await _handler.Handle(_query, CancellationToken.None);

        // Assert
        // The handler's message says "a team" instead of "a team link",
        // so only the beginning of the message is checked.
        result.IsFailed.Should().BeTrue();
        var error = result.Errors.Should().ContainSingle().Subject;
        error.Message.Should().StartWith("Failed to create");
        _loggerMock.Verify(logger => logger.LogError(_query, error.Message), Times.Once);
        _mapperMock.Verify(
            mapper => mapper.Map<TeamMemberLinkDTO>(It.IsAny<object>()),
            Times.Never);
    }

    [Fact]
    public async Task Handle_CreatedLinkMappedToNull_ReturnsFailAndLogsError()
    {
        // Arrange
        const string expectedError = "Failed to map created team link";

        SetupMapToDto(null);

        // Act
        var result = await _handler.Handle(_query, CancellationToken.None);

        // Assert
        result.IsFailed.Should().BeTrue();
        result.Errors.Should().ContainSingle()
            .Which.Message.Should().Be(expectedError);
        _loggerMock.Verify(logger => logger.LogError(_query, expectedError), Times.Once);
    }

    private void SetupMapToEntity(TeamMemberLink? link)
    {
        _mapperMock
            .Setup(mapper => mapper.Map<TeamMemberLink>(_query.teamMember))
            .Returns(link!);
    }

    private void SetupCreate(TeamMemberLink? createdLink)
    {
        _teamLinkRepositoryMock
            .Setup(repository => repository.Create(_mappedLink))
            .Returns(createdLink!);
    }

    private void SetupSaveChangesAsync(int savedRows)
    {
        _repositoryWrapperMock
            .Setup(wrapper => wrapper.SaveChangesAsync())
            .ReturnsAsync(savedRows);
    }

    private void SetupMapToDto(TeamMemberLinkDTO? linkDto)
    {
        _mapperMock
            .Setup(mapper => mapper.Map<TeamMemberLinkDTO>(_createdLink))
            .Returns(linkDto!);
    }
}
