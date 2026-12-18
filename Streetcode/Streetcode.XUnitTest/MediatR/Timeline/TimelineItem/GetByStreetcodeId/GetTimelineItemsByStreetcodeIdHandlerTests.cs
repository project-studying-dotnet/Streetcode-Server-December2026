using System.Linq.Expressions;
using AutoMapper;
using FluentAssertions;
using Microsoft.EntityFrameworkCore.Query;
using Moq;
using Streetcode.BLL.DTO.Timeline;
using Streetcode.BLL.Interfaces.Logging;
using Streetcode.BLL.MediatR.Timeline.TimelineItem.GetByStreetcodeId;
using Streetcode.DAL.Repositories.Interfaces.Base;
using Streetcode.DAL.Repositories.Interfaces.Timeline;
using Xunit;
using TimelineItemEntity = Streetcode.DAL.Entities.Timeline.TimelineItem;

namespace Streetcode.XUnitTest.MediatR.Timeline.TimelineItem.GetByStreetcodeId;

public class GetTimelineItemsByStreetcodeIdHandlerTests
{
    private const int StreetcodeId = 7;

    private readonly Mock<IRepositoryWrapper> _repositoryWrapperMock = new();
    private readonly Mock<ITimelineRepository> _timelineRepositoryMock = new();
    private readonly Mock<IMapper> _mapperMock = new();
    private readonly Mock<ILoggerService> _loggerMock = new();
    private readonly GetTimelineItemsByStreetcodeIdHandler _handler;

    public GetTimelineItemsByStreetcodeIdHandlerTests()
    {
        _repositoryWrapperMock
            .Setup(wrapper => wrapper.TimelineRepository)
            .Returns(_timelineRepositoryMock.Object);

        _handler = new GetTimelineItemsByStreetcodeIdHandler(
            _repositoryWrapperMock.Object,
            _mapperMock.Object,
            _loggerMock.Object);
    }

    [Fact]
    public async Task Handle_ItemsExist_ReturnsOkWithMappedItems()
    {
        var items = new List<TimelineItemEntity>
        {
            new() { Id = 1, StreetcodeId = StreetcodeId, Title = "First" },
        };
        var itemDtos = new List<TimelineItemDTO>
        {
            new() { Id = 1, Title = "First" },
        };

        SetupGetAllAsync(items);
        SetupMapper(items, itemDtos);

        var result = await _handler.Handle(new GetTimelineItemsByStreetcodeIdQuery(StreetcodeId), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        result.Value.Should().BeSameAs(itemDtos);
        VerifyNothingLogged();
    }

    [Fact]
    public async Task Handle_StreetcodeHasNoItems_ReturnsOkWithEmptyCollection()
    {
        var items = new List<TimelineItemEntity>();

        SetupGetAllAsync(items);
        SetupMapper(items, new List<TimelineItemDTO>());

        var result = await _handler.Handle(new GetTimelineItemsByStreetcodeIdQuery(StreetcodeId), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        result.Value.Should().BeEmpty();
        VerifyNothingLogged();
    }

    [Fact]
    public async Task Handle_RepositoryReturnsNull_ReturnsFailWithIdAndLogsError()
    {
        var expectedError = $"Cannot find any timeline item by the streetcode id: {StreetcodeId}";
        var query = new GetTimelineItemsByStreetcodeIdQuery(StreetcodeId);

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
    public async Task Handle_AnyRequest_SearchesItemsByRequestStreetcodeIdWithInclude()
    {
        Expression<Func<TimelineItemEntity, bool>>? capturedPredicate = null;
        Func<IQueryable<TimelineItemEntity>, IIncludableQueryable<TimelineItemEntity, object>>? capturedInclude = null;

        _timelineRepositoryMock
            .Setup(repository => repository.GetAllAsync(
                It.IsAny<Expression<Func<TimelineItemEntity, bool>>>(),
                It.IsAny<Func<IQueryable<TimelineItemEntity>, IIncludableQueryable<TimelineItemEntity, object>>>()))
            .Callback((
                Expression<Func<TimelineItemEntity, bool>>? predicate,
                Func<IQueryable<TimelineItemEntity>, IIncludableQueryable<TimelineItemEntity, object>>? include) =>
            {
                capturedPredicate = predicate;
                capturedInclude = include;
            })
            .ReturnsAsync(new List<TimelineItemEntity>());

        await _handler.Handle(new GetTimelineItemsByStreetcodeIdQuery(StreetcodeId), CancellationToken.None);

        capturedPredicate.Should().NotBeNull();
        var matches = capturedPredicate!.Compile();
        matches(new TimelineItemEntity { StreetcodeId = StreetcodeId }).Should().BeTrue();
        matches(new TimelineItemEntity { StreetcodeId = StreetcodeId + 1 }).Should().BeFalse();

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
