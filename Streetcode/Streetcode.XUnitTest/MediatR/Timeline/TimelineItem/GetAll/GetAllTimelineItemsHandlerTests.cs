using System.Linq.Expressions;
using AutoMapper;
using FluentAssertions;
using Microsoft.EntityFrameworkCore.Query;
using Moq;
using Streetcode.BLL.DTO.Timeline;
using Streetcode.BLL.Interfaces.Logging;
using Streetcode.BLL.MediatR.Timeline.TimelineItem.GetAll;
using Streetcode.DAL.Repositories.Interfaces.Base;
using Streetcode.DAL.Repositories.Interfaces.Timeline;
using Xunit;
using TimelineItemEntity = Streetcode.DAL.Entities.Timeline.TimelineItem;

namespace Streetcode.XUnitTest.MediatR.Timeline.TimelineItem.GetAll;

public class GetAllTimelineItemsHandlerTests
{
    private readonly Mock<IRepositoryWrapper> _repositoryWrapperMock = new();
    private readonly Mock<ITimelineRepository> _timelineRepositoryMock = new();
    private readonly Mock<IMapper> _mapperMock = new();
    private readonly Mock<ILoggerService> _loggerMock = new();
    private readonly GetAllTimelineItemsHandler _handler;

    public GetAllTimelineItemsHandlerTests()
    {
        _repositoryWrapperMock
            .Setup(wrapper => wrapper.TimelineRepository)
            .Returns(_timelineRepositoryMock.Object);

        _handler = new GetAllTimelineItemsHandler(
            _repositoryWrapperMock.Object,
            _mapperMock.Object,
            _loggerMock.Object);
    }

    [Fact]
    public async Task Handle_ItemsExist_ReturnsOkWithMappedItems()
    {
        var items = new List<TimelineItemEntity>
        {
            new() { Id = 1, Title = "First" },
            new() { Id = 2, Title = "Second" },
        };
        var itemDtos = new List<TimelineItemDTO>
        {
            new() { Id = 1, Title = "First" },
            new() { Id = 2, Title = "Second" },
        };

        SetupGetAllAsync(items);
        SetupMapper(items, itemDtos);

        var result = await _handler.Handle(new GetAllTimelineItemsQuery(), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        result.Value.Should().BeSameAs(itemDtos);
        VerifyNothingLogged();
    }

    [Fact]
    public async Task Handle_NoItems_ReturnsOkWithEmptyCollection()
    {
        var items = new List<TimelineItemEntity>();

        SetupGetAllAsync(items);
        SetupMapper(items, new List<TimelineItemDTO>());

        var result = await _handler.Handle(new GetAllTimelineItemsQuery(), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        result.Value.Should().BeEmpty();
        VerifyNothingLogged();
    }

    [Fact]
    public async Task Handle_RepositoryReturnsNull_ReturnsFailAndLogsError()
    {
        const string expectedError = "Cannot find any timelineItem";
        var query = new GetAllTimelineItemsQuery();

        SetupGetAllAsync(null);

        var result = await _handler.Handle(query, CancellationToken.None);

        result.IsFailed.Should().BeTrue();
        result.Errors.Should().ContainSingle()
            .Which.Message.Should().Be(expectedError);
        _loggerMock.Verify(logger => logger.LogError(query, expectedError), Times.Once);
        _mapperMock.Verify(
            mapper => mapper.Map<IEnumerable<TimelineItemDTO>>(It.IsAny<object>()),
            Times.Never);
    }

    [Fact]
    public async Task Handle_AnyRequest_RequestsItemsWithIncludedHistoricalContexts()
    {
        Func<IQueryable<TimelineItemEntity>, IIncludableQueryable<TimelineItemEntity, object>>? capturedInclude = null;

        _timelineRepositoryMock
            .Setup(repository => repository.GetAllAsync(
                It.IsAny<Expression<Func<TimelineItemEntity, bool>>>(),
                It.IsAny<Func<IQueryable<TimelineItemEntity>, IIncludableQueryable<TimelineItemEntity, object>>>()))
            .Callback((
                Expression<Func<TimelineItemEntity, bool>>? predicate,
                Func<IQueryable<TimelineItemEntity>, IIncludableQueryable<TimelineItemEntity, object>>? include) =>
                capturedInclude = include)
            .ReturnsAsync(new List<TimelineItemEntity>());

        await _handler.Handle(new GetAllTimelineItemsQuery(), CancellationToken.None);

        capturedInclude.Should().NotBeNull();
    }

    private void SetupGetAllAsync(IEnumerable<TimelineItemEntity>? items)
    {
        _timelineRepositoryMock
            .Setup(repository => repository.GetAllAsync(
                It.IsAny<Expression<Func<TimelineItemEntity, bool>>>(),
                It.IsAny<Func<IQueryable<TimelineItemEntity>, IIncludableQueryable<TimelineItemEntity, object>>>()))
            .ReturnsAsync(items!);
    }

    private void SetupMapper(IEnumerable<TimelineItemEntity> items, IEnumerable<TimelineItemDTO> itemDtos)
    {
        _mapperMock
            .Setup(mapper => mapper.Map<IEnumerable<TimelineItemDTO>>(items))
            .Returns(itemDtos);
    }

    private void VerifyNothingLogged()
    {
        _loggerMock.Verify(
            logger => logger.LogError(It.IsAny<object>(), It.IsAny<string>()),
            Times.Never);
    }
}
