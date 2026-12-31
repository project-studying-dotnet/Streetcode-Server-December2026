using System.Linq.Expressions;
using AutoMapper;
using FluentAssertions;
using Microsoft.EntityFrameworkCore.Query;
using Moq;
using Streetcode.BLL.DTO.AdditionalContent.Tag;
using Streetcode.BLL.DTO.Streetcode;
using Streetcode.BLL.Interfaces.Logging;
using Streetcode.BLL.MediatR.Streetcode.Streetcode.GetByTransliterationUrl;
using Streetcode.DAL.Entities.AdditionalContent;
using Streetcode.DAL.Entities.Streetcode;
using Streetcode.DAL.Repositories.Interfaces.AdditionalContent;
using Streetcode.DAL.Repositories.Interfaces.Base;
using Streetcode.DAL.Repositories.Interfaces.Streetcode;
using Streetcode.XUnitTest.Specifications;
using Xunit;

namespace Streetcode.XUnitTest.MediatR.Streetcode.Streetcode.GetByTransliterationUrl;

public class GetStreetcodeByTransliterationUrlHandlerTests
{
    private const int StreetcodeId = 7;
    private const string Url = "lesia-ukrainka";

    private readonly Mock<IRepositoryWrapper> _repositoryWrapperMock = new();
    private readonly Mock<IStreetcodeRepository> _streetcodeRepositoryMock = new();
    private readonly Mock<IStreetcodeTagIndexRepository> _tagIndexRepositoryMock = new();
    private readonly Mock<IMapper> _mapperMock = new();
    private readonly Mock<ILoggerService> _loggerMock = new();
    private readonly GetStreetcodeByTransliterationUrlHandler _handler;

    public GetStreetcodeByTransliterationUrlHandlerTests()
    {
        _repositoryWrapperMock
            .Setup(wrapper => wrapper.StreetcodeRepository)
            .Returns(_streetcodeRepositoryMock.Object);
        _repositoryWrapperMock
            .Setup(wrapper => wrapper.StreetcodeTagIndexRepository)
            .Returns(_tagIndexRepositoryMock.Object);

        _handler = new GetStreetcodeByTransliterationUrlHandler(
            _repositoryWrapperMock.Object,
            _mapperMock.Object,
            _loggerMock.Object);
    }

    [Fact]
    public async Task Handle_StreetcodeExists_ReturnsItWithTagsSortedByIndex()
    {
        // Arrange
        var streetcode = new StreetcodeContent { Id = StreetcodeId, TransliterationUrl = Url };

        SetupStreetcodes(new StreetcodeContent { Id = StreetcodeId + 1, TransliterationUrl = "another-url" }, streetcode);
        _tagIndexRepositoryMock.SetupRows(new List<StreetcodeTagIndex>
        {
            new() { StreetcodeId = StreetcodeId, TagId = 1, Index = 2 },
            new() { StreetcodeId = StreetcodeId, TagId = 2, Index = 1 },
            new() { StreetcodeId = StreetcodeId + 1, TagId = 3, Index = 0 },
        });
        _mapperMock
            .Setup(mapper => mapper.Map<StreetcodeDTO>(streetcode))
            .Returns(new StreetcodeDTO { Id = StreetcodeId });
        _mapperMock
            .Setup(mapper => mapper.Map<List<StreetcodeTagDTO>>(It.IsAny<IEnumerable<StreetcodeTagIndex>>()))
            .Returns((object source) => ((IEnumerable<StreetcodeTagIndex>)source)
                .Select(tagIndex => new StreetcodeTagDTO { Id = tagIndex.TagId })
                .ToList());

        // Act
        var result = await _handler.Handle(new GetStreetcodeByTransliterationUrlQuery(Url), CancellationToken.None);

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Value.Id.Should().Be(StreetcodeId);
        result.Value.Tags.Select(tag => tag.Id).Should().Equal(2, 1);
    }

    [Fact]
    public async Task Handle_StreetcodeNotFound_ReturnsFailAndLogsError()
    {
        // Arrange
        var expectedError = $"Cannot find streetcode by transliteration url: {Url}";
        var query = new GetStreetcodeByTransliterationUrlQuery(Url);

        SetupStreetcodes(new StreetcodeContent { Id = StreetcodeId + 1, TransliterationUrl = "another-url" });

        // Act
        var result = await _handler.Handle(query, CancellationToken.None);

        // Assert
        result.IsFailed.Should().BeTrue();
        result.Errors.Should().ContainSingle()
            .Which.Message.Should().Be(expectedError);
        _loggerMock.Verify(logger => logger.LogError(query, expectedError), Times.Once);
    }

    private void SetupStreetcodes(params StreetcodeContent[] streetcodes)
    {
        _streetcodeRepositoryMock
            .Setup(repository => repository.GetFirstOrDefaultAsync(
                It.IsAny<Expression<Func<StreetcodeContent, bool>>>(),
                It.IsAny<Func<IQueryable<StreetcodeContent>, IIncludableQueryable<StreetcodeContent, object>>>()))
            .ReturnsAsync((
                Expression<Func<StreetcodeContent, bool>> predicate,
                Func<IQueryable<StreetcodeContent>, IIncludableQueryable<StreetcodeContent, object>>? _) =>
                streetcodes.FirstOrDefault(predicate.Compile()));
    }
}
