using System.Linq.Expressions;
using AutoMapper;
using FluentAssertions;
using Moq;
using Streetcode.BLL.DTO.Streetcode.RelatedFigure;
using Streetcode.BLL.Interfaces.Logging;
using Streetcode.BLL.MediatR.Streetcode.RelatedFigure.GetByStreetcodeId;
using Streetcode.DAL.Entities.Media.Images;
using Streetcode.DAL.Entities.Streetcode;
using Streetcode.DAL.Enums;
using Streetcode.DAL.Repositories.Interfaces.Base;
using Streetcode.DAL.Repositories.Interfaces.Streetcode;
using Streetcode.XUnitTest.Specifications;
using Xunit;
using RelatedFigureEntity = Streetcode.DAL.Entities.Streetcode.RelatedFigure;

namespace Streetcode.XUnitTest.MediatR.Streetcode.RelatedFigure.GetByStreetcodeId;

public class GetRelatedFiguresByStreetcodeIdHandlerTests
{
    private const int StreetcodeId = 7;

    private readonly Mock<IRepositoryWrapper> _repositoryWrapperMock = new();
    private readonly Mock<IStreetcodeRepository> _streetcodeRepositoryMock = new();
    private readonly Mock<IRelatedFigureRepository> _relatedFigureRepositoryMock = new();
    private readonly Mock<IMapper> _mapperMock = new();
    private readonly Mock<ILoggerService> _loggerMock = new();
    private readonly GetRelatedFiguresByStreetcodeIdHandler _handler;

    public GetRelatedFiguresByStreetcodeIdHandlerTests()
    {
        _repositoryWrapperMock
            .Setup(wrapper => wrapper.StreetcodeRepository)
            .Returns(_streetcodeRepositoryMock.Object);
        _repositoryWrapperMock
            .Setup(wrapper => wrapper.RelatedFigureRepository)
            .Returns(_relatedFigureRepositoryMock.Object);
        _mapperMock
            .Setup(mapper => mapper.Map<IEnumerable<RelatedFigureDTO>>(It.IsAny<IEnumerable<StreetcodeContent>>()))
            .Returns((object source) => ((IEnumerable<StreetcodeContent>)source)
                .Select(streetcode => new RelatedFigureDTO { Id = streetcode.Id }));

        _handler = new GetRelatedFiguresByStreetcodeIdHandler(
            _mapperMock.Object,
            _repositoryWrapperMock.Object,
            _loggerMock.Object);
    }

    [Fact]
    public async Task Handle_RelatedFiguresExist_ReturnsPublishedFromBothDirections()
    {
        // Arrange
        SetupRelatedFigures(
            new RelatedFigureEntity { ObserverId = 1, TargetId = StreetcodeId },
            new RelatedFigureEntity { ObserverId = StreetcodeId, TargetId = 2 },
            new RelatedFigureEntity { ObserverId = StreetcodeId, TargetId = 3 },
            new RelatedFigureEntity { ObserverId = 1, TargetId = 4 });
        _streetcodeRepositoryMock.SetupRows(new List<StreetcodeContent>
        {
            new() { Id = 1, Status = StreetcodeStatus.Published },
            new() { Id = 2, Status = StreetcodeStatus.Published },
            new() { Id = 3, Status = StreetcodeStatus.Draft },
            new() { Id = 4, Status = StreetcodeStatus.Published },
        });

        // Act
        var result = await _handler.Handle(new GetRelatedFigureByStreetcodeIdQuery(StreetcodeId), CancellationToken.None);

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Value.Select(figure => figure.Id).Should().Equal(1, 2);
    }

    [Fact]
    public async Task Handle_FigureHasImages_SortsThemByAlt()
    {
        // Arrange
        var streetcode = new StreetcodeContent
        {
            Id = 1,
            Status = StreetcodeStatus.Published,
            Images = new List<Image>
            {
                new() { Id = 10, ImageDetails = new ImageDetails { Alt = "1" } },
                new() { Id = 11, ImageDetails = new ImageDetails { Alt = "0" } },
            },
        };

        SetupRelatedFigures(new RelatedFigureEntity { ObserverId = 1, TargetId = StreetcodeId });
        _streetcodeRepositoryMock.SetupRows(new List<StreetcodeContent> { streetcode });

        // Act
        await _handler.Handle(new GetRelatedFigureByStreetcodeIdQuery(StreetcodeId), CancellationToken.None);

        // Assert
        streetcode.Images.Select(image => image.Id).Should().Equal(11, 10);
    }

    [Fact]
    public async Task Handle_RepositoryReturnsNull_ReturnsFailAndLogsError()
    {
        // Arrange
        var expectedError = $"Cannot find any related figures by a streetcode id: {StreetcodeId}";
        var query = new GetRelatedFigureByStreetcodeIdQuery(StreetcodeId);

        SetupRelatedFigures();
        _streetcodeRepositoryMock.SetupRows<IStreetcodeRepository, StreetcodeContent>(null);

        // Act
        var result = await _handler.Handle(query, CancellationToken.None);

        // Assert
        result.IsFailed.Should().BeTrue();
        result.Errors.Should().ContainSingle()
            .Which.Message.Should().Be(expectedError);
        _loggerMock.Verify(logger => logger.LogError(query, expectedError), Times.Once);
    }

    [Fact]
    public async Task Handle_RelatedFiguresCannotBeRead_ReturnsFailAndLogsError()
    {
        // Arrange
        var expectedError = $"Cannot find any related figures by a streetcode id: {StreetcodeId}";
        var query = new GetRelatedFigureByStreetcodeIdQuery(StreetcodeId);

        _relatedFigureRepositoryMock
            .Setup(repository => repository.FindAll(It.IsAny<Expression<Func<RelatedFigureEntity, bool>>>()))
            .Throws<ArgumentNullException>();

        // Act
        var result = await _handler.Handle(query, CancellationToken.None);

        // Assert
        result.IsFailed.Should().BeTrue();
        result.Errors.Should().ContainSingle()
            .Which.Message.Should().Be(expectedError);
        _loggerMock.Verify(logger => logger.LogError(query, expectedError), Times.Once);
    }

    private void SetupRelatedFigures(params RelatedFigureEntity[] relatedFigures)
    {
        _relatedFigureRepositoryMock
            .Setup(repository => repository.FindAll(It.IsAny<Expression<Func<RelatedFigureEntity, bool>>>()))
            .Returns((Expression<Func<RelatedFigureEntity, bool>> predicate) =>
                relatedFigures.AsQueryable().Where(predicate));
    }
}
