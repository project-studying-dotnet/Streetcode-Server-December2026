using AutoMapper;
using FluentAssertions;
using Moq;
using Streetcode.BLL.DTO.Streetcode.RelatedFigure;
using Streetcode.BLL.Interfaces.Logging;
using Streetcode.BLL.MediatR.Streetcode.RelatedFigure.GetByTagId;
using Streetcode.DAL.Entities.AdditionalContent;
using Streetcode.DAL.Entities.Streetcode;
using Streetcode.DAL.Enums;
using Streetcode.DAL.Repositories.Interfaces.Base;
using Streetcode.DAL.Repositories.Interfaces.Streetcode;
using Streetcode.XUnitTest.Specifications;
using Xunit;

namespace Streetcode.XUnitTest.MediatR.Streetcode.RelatedFigure.GetByTagId;

public class GetRelatedFiguresByTagIdHandlerTests
{
    private const int TagId = 5;

    private readonly Mock<IRepositoryWrapper> _repositoryWrapperMock = new();
    private readonly Mock<IStreetcodeRepository> _streetcodeRepositoryMock = new();
    private readonly Mock<IMapper> _mapperMock = new();
    private readonly Mock<ILoggerService> _loggerMock = new();
    private readonly GetRelatedFiguresByTagIdHandler _handler;

    public GetRelatedFiguresByTagIdHandlerTests()
    {
        _repositoryWrapperMock
            .Setup(wrapper => wrapper.StreetcodeRepository)
            .Returns(_streetcodeRepositoryMock.Object);
        _mapperMock
            .Setup(mapper => mapper.Map<IEnumerable<RelatedFigureDTO>>(It.IsAny<IEnumerable<StreetcodeContent>>()))
            .Returns((object source) => ((IEnumerable<StreetcodeContent>)source)
                .Select(streetcode => new RelatedFigureDTO { Id = streetcode.Id }));

        _handler = new GetRelatedFiguresByTagIdHandler(
            _repositoryWrapperMock.Object,
            _mapperMock.Object,
            _loggerMock.Object);
    }

    [Fact]
    public async Task Handle_StreetcodesExist_ReturnsOnlyPublishedWithTag()
    {
        // Arrange
        _streetcodeRepositoryMock.SetupRows(new List<StreetcodeContent>
        {
            CreateStreetcode(1, StreetcodeStatus.Published, TagId),
            CreateStreetcode(2, StreetcodeStatus.Draft, TagId),
            CreateStreetcode(3, StreetcodeStatus.Published, TagId + 1),
        });

        // Act
        var result = await _handler.Handle(new GetRelatedFiguresByTagIdQuery(TagId), CancellationToken.None);

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Value.Select(streetcode => streetcode.Id).Should().Equal(1);
    }

    [Fact]
    public async Task Handle_RepositoryReturnsNull_ReturnsFailAndLogsError()
    {
        // Arrange
        var expectedError = $"Cannot find any streetcode with corresponding tagid: {TagId}";
        var query = new GetRelatedFiguresByTagIdQuery(TagId);

        _streetcodeRepositoryMock.SetupRows<IStreetcodeRepository, StreetcodeContent>(null);

        // Act
        var result = await _handler.Handle(query, CancellationToken.None);

        // Assert
        result.IsFailed.Should().BeTrue();
        result.Errors.Should().ContainSingle()
            .Which.Message.Should().Be(expectedError);
        _loggerMock.Verify(logger => logger.LogError(query, expectedError), Times.Once);
    }

    private static StreetcodeContent CreateStreetcode(int id, StreetcodeStatus status, int tagId)
    {
        return new StreetcodeContent { Id = id, Status = status, Tags = new List<Tag> { new() { Id = tagId } } };
    }
}
