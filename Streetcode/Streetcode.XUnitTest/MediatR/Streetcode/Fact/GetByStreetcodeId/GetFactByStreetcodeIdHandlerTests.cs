using System.Linq.Expressions;
using AutoMapper;
using FluentAssertions;
using Microsoft.EntityFrameworkCore.Query;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using Streetcode.BLL.Interfaces.BlobStorage;
using Streetcode.BLL.Interfaces.Logging;
using Streetcode.BLL.Mapping.Media.Images;
using Streetcode.BLL.Mapping.Streetcode.TextContent;
using Streetcode.BLL.MediatR.Streetcode.Fact.GetByStreetcodeId;
using Streetcode.DAL.Entities.Media.Images;
using Streetcode.DAL.Repositories.Interfaces.Base;
using Streetcode.DAL.Repositories.Interfaces.Streetcode.TextContent;
using Xunit;
using FactEntity = Streetcode.DAL.Entities.Streetcode.TextContent.Fact;

namespace Streetcode.XUnitTest.MediatR.Streetcode.Fact.GetByStreetcodeId;

public class GetFactByStreetcodeIdHandlerTests
{
    private const int StreetcodeId = 1;

    private readonly Mock<IRepositoryWrapper> _repositoryWrapperMock = new();
    private readonly Mock<IFactRepository> _factRepositoryMock = new();
    private readonly Mock<IBlobService> _blobServiceMock = new();
    private readonly Mock<ILoggerService> _loggerMock = new();
    private readonly GetFactByStreetcodeIdHandler _handler;

    public GetFactByStreetcodeIdHandlerTests()
    {
        _repositoryWrapperMock
            .Setup(wrapper => wrapper.FactRepository)
            .Returns(_factRepositoryMock.Object);

        var mapper = new MapperConfiguration(
            config =>
            {
                config.AddProfile<FactProfile>();
                config.AddProfile<ImageProfile>();
                config.AddProfile<ImageDetailsProfile>();
            },
            NullLoggerFactory.Instance).CreateMapper();

        _handler = new GetFactByStreetcodeIdHandler(
            _repositoryWrapperMock.Object,
            mapper,
            _blobServiceMock.Object,
            _loggerMock.Object);
    }

    [Fact]
    public async Task Handle_FactsExist_ReturnsFactsOrderedByIndex()
    {
        // Arrange
        SetupFactRepository(new List<FactEntity>
        {
            CreateFact(id: 1, index: 3),
            CreateFact(id: 2, index: 1),
            CreateFact(id: 3, index: 2),
        });

        // Act
        var result = await _handler.Handle(new GetFactByStreetcodeIdQuery(StreetcodeId), CancellationToken.None);

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Value.Select(fact => fact.Index).Should().Equal(1, 2, 3);
        result.Value.Select(fact => fact.Id).Should().Equal(2, 3, 1);
    }

    [Fact]
    public async Task Handle_FactHasImage_ReturnsImageWithBase64AndCaption()
    {
        // Arrange
        var fact = CreateFact(id: 1, index: 1);
        fact.ImageId = 10;
        fact.Image = new Image
        {
            Id = 10,
            BlobName = "fact.png",
            MimeType = "image/png",
            ImageDetails = new ImageDetails { Id = 5, Alt = "Caption", ImageId = 10 },
        };
        SetupFactRepository(new List<FactEntity> { fact });
        _blobServiceMock
            .Setup(service => service.FindFileInStorageAsBase64("fact.png"))
            .Returns("base64-content");

        // Act
        var result = await _handler.Handle(new GetFactByStreetcodeIdQuery(StreetcodeId), CancellationToken.None);

        // Assert
        var factDto = result.Value.Single();
        factDto.ImageId.Should().Be(10);
        factDto.Image.Should().NotBeNull();
        factDto.Image!.Base64.Should().Be("base64-content");
        factDto.Image.MimeType.Should().Be("image/png");
        factDto.Image.ImageDetails!.Alt.Should().Be("Caption");
    }

    [Fact]
    public async Task Handle_FactWithoutImage_ReturnsNullImageAndSkipsBlobStorage()
    {
        // Arrange
        SetupFactRepository(new List<FactEntity> { CreateFact(id: 1, index: 1) });

        // Act
        var result = await _handler.Handle(new GetFactByStreetcodeIdQuery(StreetcodeId), CancellationToken.None);

        // Assert
        var factDto = result.Value.Single();
        factDto.ImageId.Should().BeNull();
        factDto.Image.Should().BeNull();
        _blobServiceMock.Verify(
            service => service.FindFileInStorageAsBase64(It.IsAny<string>()),
            Times.Never);
    }

    [Fact]
    public async Task Handle_StreetcodeHasNoFacts_ReturnsEmptyList()
    {
        // Arrange
        SetupFactRepository(new List<FactEntity>());

        // Act
        var result = await _handler.Handle(new GetFactByStreetcodeIdQuery(StreetcodeId), CancellationToken.None);

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Value.Should().BeEmpty();
    }

    [Fact]
    public async Task Handle_RepositoryReturnsNull_ReturnsFailAndLogsError()
    {
        // Arrange
        var expectedError = $"Cannot find any fact by the streetcode id: {StreetcodeId}";
        var query = new GetFactByStreetcodeIdQuery(StreetcodeId);
        SetupFactRepository(null);

        // Act
        var result = await _handler.Handle(query, CancellationToken.None);

        // Assert
        result.IsFailed.Should().BeTrue();
        result.Errors.Should().ContainSingle()
            .Which.Message.Should().Be(expectedError);
        _loggerMock.Verify(logger => logger.LogError(query, expectedError), Times.Once);
    }

    [Fact]
    public async Task Handle_AnyRequest_SearchesFactsByRequestStreetcodeId()
    {
        // Arrange
        Expression<Func<FactEntity, bool>>? capturedPredicate = null;
        _factRepositoryMock
            .Setup(repository => repository.GetAllAsync(
                It.IsAny<Expression<Func<FactEntity, bool>>>(),
                It.IsAny<Func<IQueryable<FactEntity>, IIncludableQueryable<FactEntity, object>>>()))
            .Callback((
                Expression<Func<FactEntity, bool>>? predicate,
                Func<IQueryable<FactEntity>, IIncludableQueryable<FactEntity, object>>? include) =>
                capturedPredicate = predicate)
            .ReturnsAsync(new List<FactEntity>());

        // Act
        await _handler.Handle(new GetFactByStreetcodeIdQuery(StreetcodeId), CancellationToken.None);

        // Assert
        var matches = capturedPredicate!.Compile();
        matches(new FactEntity { StreetcodeId = StreetcodeId }).Should().BeTrue();
        matches(new FactEntity { StreetcodeId = StreetcodeId + 1 }).Should().BeFalse();
    }

    private static FactEntity CreateFact(int id, int index) => new()
    {
        Id = id,
        Index = index,
        Title = $"Title {id}",
        FactContent = $"Content {id}",
        StreetcodeId = StreetcodeId,
    };

    private void SetupFactRepository(IEnumerable<FactEntity>? facts)
    {
        _factRepositoryMock
            .Setup(repository => repository.GetAllAsync(
                It.IsAny<Expression<Func<FactEntity, bool>>>(),
                It.IsAny<Func<IQueryable<FactEntity>, IIncludableQueryable<FactEntity, object>>>()))
            .ReturnsAsync(facts!);
    }
}
