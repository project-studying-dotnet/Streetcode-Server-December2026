using System.Linq.Expressions;
using Ardalis.Specification;
using AutoMapper;
using FluentAssertions;
using Microsoft.EntityFrameworkCore.Query;
using Moq;
using Streetcode.BLL.DTO.Transactions;
using Streetcode.BLL.Interfaces.Logging;
using Streetcode.BLL.MediatR.ResultVariations;
using Streetcode.BLL.MediatR.Transactions.TransactionLink.GetByStreetcodeId;
using Streetcode.DAL.Entities.Streetcode;
using Streetcode.DAL.Repositories.Interfaces.Base;
using Streetcode.DAL.Repositories.Interfaces.Streetcode;
using Streetcode.DAL.Repositories.Interfaces.Transactions;
using Xunit;
using TransactionLinkEntity = Streetcode.DAL.Entities.Transactions.TransactionLink;

namespace Streetcode.XUnitTest.MediatR.Transactions.TransactionLink.GetByStreetcodeId;

public class GetTransactLinkByStreetcodeIdHandlerTests
{
    private const int StreetcodeId = 7;

    private readonly Mock<IRepositoryWrapper> _repositoryWrapperMock = new();
    private readonly Mock<ITransactLinksRepository> _linkRepositoryMock = new();
    private readonly Mock<IStreetcodeRepository> _streetcodeRepositoryMock = new();
    private readonly Mock<IMapper> _mapperMock = new();
    private readonly Mock<ILoggerService> _loggerMock = new();
    private readonly GetTransactLinkByStreetcodeIdHandler _handler;

    public GetTransactLinkByStreetcodeIdHandlerTests()
    {
        _repositoryWrapperMock
            .Setup(wrapper => wrapper.TransactLinksRepository)
            .Returns(_linkRepositoryMock.Object);
        _repositoryWrapperMock
            .Setup(wrapper => wrapper.StreetcodeRepository)
            .Returns(_streetcodeRepositoryMock.Object);

        _handler = new GetTransactLinkByStreetcodeIdHandler(
            _repositoryWrapperMock.Object,
            _mapperMock.Object,
            _loggerMock.Object);
    }

    [Fact]
    public async Task Handle_LinkExists_ReturnsOkWithoutCheckingStreetcode()
    {
        // Arrange
        var link = new TransactionLinkEntity { Id = 1, StreetcodeId = StreetcodeId };
        var linkDto = new TransactLinkDTO { Id = 1, StreetcodeId = StreetcodeId };

        SetupLinkRepository(link);
        _mapperMock
            .Setup(mapper => mapper.Map<TransactLinkDTO>(link))
            .Returns(linkDto);

        // Act
        var result = await _handler.Handle(new GetTransactLinkByStreetcodeIdQuery(StreetcodeId), CancellationToken.None);

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Value.Should().BeSameAs(linkDto);
        _streetcodeRepositoryMock.Verify(
            repository => repository.AnyBySpecAsync(It.IsAny<ISpecification<StreetcodeContent>>()),
            Times.Never);
    }

    [Fact]
    public async Task Handle_LinkNotFoundButStreetcodeExists_ReturnsNullResult()
    {
        // Arrange
        SetupLinkRepository(null);
        SetupStreetcodeRepository(true);

        // Act
        var result = await _handler.Handle(new GetTransactLinkByStreetcodeIdQuery(StreetcodeId), CancellationToken.None);

        // Assert
        result.Should().BeOfType<NullResult<TransactLinkDTO>>();
        result.IsSuccess.Should().BeTrue();
        result.Value.Should().BeNull();
        _loggerMock.Verify(
            logger => logger.LogError(It.IsAny<object>(), It.IsAny<string>()),
            Times.Never);
    }

    [Fact]
    public async Task Handle_LinkAndStreetcodeNotFound_ReturnsFailAndLogsError()
    {
        // Arrange
        var expectedError = $"Cannot find a transaction link by a streetcode id: {StreetcodeId}, because such streetcode doesn`t exist";
        var query = new GetTransactLinkByStreetcodeIdQuery(StreetcodeId);

        SetupLinkRepository(null);
        SetupStreetcodeRepository(false);

        // Act
        var result = await _handler.Handle(query, CancellationToken.None);

        // Assert
        result.IsFailed.Should().BeTrue();
        result.Errors.Should().ContainSingle()
            .Which.Message.Should().Be(expectedError);
        _loggerMock.Verify(logger => logger.LogError(query, expectedError), Times.Once);
    }

    [Fact]
    public async Task Handle_AnyRequest_SearchesLinkAndStreetcodeByRequestStreetcodeId()
    {
        // Arrange
        Expression<Func<TransactionLinkEntity, bool>>? linkPredicate = null;
        ISpecification<StreetcodeContent>? streetcodeSpecification = null;

        _linkRepositoryMock
            .Setup(repository => repository.GetFirstOrDefaultAsync(
                It.IsAny<Expression<Func<TransactionLinkEntity, bool>>>(),
                It.IsAny<Func<IQueryable<TransactionLinkEntity>, IIncludableQueryable<TransactionLinkEntity, object>>>()))
            .Callback((
                Expression<Func<TransactionLinkEntity, bool>>? predicate,
                Func<IQueryable<TransactionLinkEntity>, IIncludableQueryable<TransactionLinkEntity, object>>? _) =>
                linkPredicate = predicate)
            .ReturnsAsync((TransactionLinkEntity?)null);
        _streetcodeRepositoryMock
            .Setup(repository => repository.AnyBySpecAsync(It.IsAny<ISpecification<StreetcodeContent>>()))
            .Callback((ISpecification<StreetcodeContent> specification) => streetcodeSpecification = specification)
            .ReturnsAsync(true);

        // Act
        await _handler.Handle(new GetTransactLinkByStreetcodeIdQuery(StreetcodeId), CancellationToken.None);

        // Assert
        linkPredicate.Should().NotBeNull();
        var linkMatches = linkPredicate!.Compile();
        linkMatches(new TransactionLinkEntity { StreetcodeId = StreetcodeId }).Should().BeTrue();
        linkMatches(new TransactionLinkEntity { StreetcodeId = StreetcodeId + 1 }).Should().BeFalse();

        streetcodeSpecification.Should().NotBeNull();
        streetcodeSpecification!.IsSatisfiedBy(new StreetcodeContent { Id = StreetcodeId }).Should().BeTrue();
        streetcodeSpecification.IsSatisfiedBy(new StreetcodeContent { Id = StreetcodeId + 1 }).Should().BeFalse();
    }

    private void SetupLinkRepository(TransactionLinkEntity? link)
    {
        _linkRepositoryMock
            .Setup(repository => repository.GetFirstOrDefaultAsync(
                It.IsAny<Expression<Func<TransactionLinkEntity, bool>>>(),
                It.IsAny<Func<IQueryable<TransactionLinkEntity>, IIncludableQueryable<TransactionLinkEntity, object>>>()))
            .ReturnsAsync(link);
    }

    private void SetupStreetcodeRepository(bool exists)
    {
        _streetcodeRepositoryMock
            .Setup(repository => repository.AnyBySpecAsync(It.IsAny<ISpecification<StreetcodeContent>>()))
            .ReturnsAsync(exists);
    }
}
