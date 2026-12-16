using System.Linq.Expressions;
using AutoMapper;
using FluentAssertions;
using Microsoft.EntityFrameworkCore.Query;
using Moq;
using Streetcode.BLL.DTO.Timeline;
using Streetcode.BLL.Interfaces.Logging;
using Streetcode.BLL.MediatR.Timeline.TimelineItem.GetById;
using Streetcode.DAL.Repositories.Interfaces.Base;
using Streetcode.DAL.Repositories.Interfaces.Timeline;
using Xunit;
using TimelineItemEntity = Streetcode.DAL.Entities.Timeline.TimelineItem;

namespace Streetcode.XUnitTest.MediatR.Timeline.TimelineItem.GetById;

public class GetTimelineItemByIdHandlerTests
{
    private const int TimelineItemId = 5;

    private readonly Mock<IRepositoryWrapper> _repositoryWrapperMock = new();
    private readonly Mock<ITimelineRepository> _timelineRepositoryMock = new();
    private readonly Mock<IMapper> _mapperMock = new();
    private readonly Mock<ILoggerService> _loggerMock = new();
    private readonly GetTimelineItemByIdHandler _handler;

    public GetTimelineItemByIdHandlerTests()
    {
        _repositoryWrapperMock
            .Setup(wrapper => wrapper.TimelineRepository)
            .Returns(_timelineRepositoryMock.Object);

        _handler = new GetTimelineItemByIdHandler(
            _repositoryWrapperMock.Object,
            _mapperMock.Object,
            _loggerMock.Object);
    }

    [Fact]
    public async Task Handle_ItemExists_ReturnsOkWithMappedItem()
    {
        var item = new TimelineItemEntity { Id = TimelineItemId, Title = "Title" };
        var itemDto = new TimelineItemDTO { Id = TimelineItemId, Title = "Title" };

        SetupGetFirstOrDefaultAsync(item);
        _mapperMock
            .Setup(mapper => mapper.Map<TimelineItemDTO>(item))
            .Returns(itemDto);

        var result = await _handler.Handle(new GetTimelineItemByIdQuery(TimelineItemId), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        result.Value.Should().BeSameAs(itemDto);
        _loggerMock.Verify(
            logger => logger.LogError(It.IsAny<object>(), It.IsAny<string>()),
            Times.Never);
    }

    [Fact]
    public async Task Handle_ItemNotFound_ReturnsFailWithIdAndLogsError()
    {
        var expectedError = $"Cannot find a timeline item with corresponding id: {TimelineItemId}";
        var query = new GetTimelineItemByIdQuery(TimelineItemId);

        SetupGetFirstOrDefaultAsync(null);

        var result = await _handler.Handle(query, CancellationToken.None);

        result.IsFailed.Should().BeTrue();
        result.Errors.Should().ContainSingle()
            .Which.Message.Should().Be(expectedError);
        _loggerMock.Verify(logger => logger.LogError(query, expectedError), Times.Once);
        _mapperMock.Verify(
            mapper => mapper.Map<TimelineItemDTO>(It.IsAny<object>()),
            Times.Never);
    }

    [Fact]
    public async Task Handle_AnyRequest_SearchesItemByRequestId()
    {
        Expression<Func<TimelineItemEntity, bool>>? capturedPredicate = null;
        Func<IQueryable<TimelineItemEntity>, IIncludableQueryable<TimelineItemEntity, object>>? capturedInclude = null;

        _timelineRepositoryMock
            .Setup(repository => repository.GetFirstOrDefaultAsync(
                It.IsAny<Expression<Func<TimelineItemEntity, bool>>>(),
                It.IsAny<Func<IQueryable<TimelineItemEntity>, IIncludableQueryable<TimelineItemEntity, object>>>()))
            .Callback((
                Expression<Func<TimelineItemEntity, bool>>? predicate,
                Func<IQueryable<TimelineItemEntity>, IIncludableQueryable<TimelineItemEntity, object>>? include) =>
            {
                capturedPredicate = predicate;
                capturedInclude = include;
            })
            .ReturnsAsync((TimelineItemEntity?)null);

        await _handler.Handle(new GetTimelineItemByIdQuery(TimelineItemId), CancellationToken.None);

        capturedPredicate.Should().NotBeNull();
        var matches = capturedPredicate!.Compile();
        matches(new TimelineItemEntity { Id = TimelineItemId }).Should().BeTrue();
        matches(new TimelineItemEntity { Id = TimelineItemId + 1 }).Should().BeFalse();

        capturedInclude.Should().NotBeNull();
    }

    private void SetupGetFirstOrDefaultAsync(TimelineItemEntity? item)
    {
        _timelineRepositoryMock
            .Setup(repository => repository.GetFirstOrDefaultAsync(
                It.IsAny<Expression<Func<TimelineItemEntity, bool>>>(),
                It.IsAny<Func<IQueryable<TimelineItemEntity>, IIncludableQueryable<TimelineItemEntity, object>>>()))
            .ReturnsAsync(item);
    }
}
