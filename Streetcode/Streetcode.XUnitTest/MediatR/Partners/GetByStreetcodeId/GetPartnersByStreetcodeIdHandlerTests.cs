using Ardalis.Specification;
using AutoMapper;
using FluentAssertions;
using Moq;
using Streetcode.BLL.DTO.Partners;
using Streetcode.BLL.Interfaces.Logging;
using Streetcode.BLL.MediatR.Partners.GetByStreetcodeId;
using Streetcode.DAL.Entities.Partners;
using Streetcode.DAL.Entities.Streetcode;
using Streetcode.DAL.Repositories.Interfaces.Base;
using Streetcode.DAL.Repositories.Interfaces.Partners;
using Streetcode.DAL.Repositories.Interfaces.Streetcode;
using Xunit;

namespace Streetcode.XUnitTest.MediatR.Partners.GetByStreetcodeId;

public class GetPartnersByStreetcodeIdHandlerTests
{
    private const int StreetcodeId = 7;

    private readonly Mock<IRepositoryWrapper> _repositoryWrapperMock = new();
    private readonly Mock<IPartnersRepository> _partnersRepositoryMock = new();
    private readonly Mock<IStreetcodeRepository> _streetcodeRepositoryMock = new();
    private readonly Mock<IMapper> _mapperMock = new();
    private readonly Mock<ILoggerService> _loggerMock = new();
    private readonly GetPartnersByStreetcodeIdHandler _handler;

    public GetPartnersByStreetcodeIdHandlerTests()
    {
        _repositoryWrapperMock
            .Setup(wrapper => wrapper.PartnersRepository)
            .Returns(_partnersRepositoryMock.Object);
        _repositoryWrapperMock
            .Setup(wrapper => wrapper.StreetcodeRepository)
            .Returns(_streetcodeRepositoryMock.Object);
        _streetcodeRepositoryMock
            .Setup(repository => repository.AnyBySpecAsync(It.IsAny<ISpecification<StreetcodeContent>>()))
            .ReturnsAsync((ISpecification<StreetcodeContent> specification) =>
                specification.IsSatisfiedBy(new StreetcodeContent { Id = StreetcodeId }));

        _handler = new GetPartnersByStreetcodeIdHandler(
            _mapperMock.Object,
            _repositoryWrapperMock.Object,
            _loggerMock.Object);
    }

    [Fact]
    public async Task Handle_StreetcodeExists_ReturnsItsPartnersAndPartnersVisibleEverywhere()
    {
        // Arrange
        SetupPartners(new List<Partner>
        {
            new() { Id = 1, Streetcodes = new List<StreetcodeContent> { new() { Id = StreetcodeId } } },
            new() { Id = 2, IsVisibleEverywhere = true },
            new() { Id = 3, Streetcodes = new List<StreetcodeContent> { new() { Id = StreetcodeId + 1 } } },
        });
        _mapperMock
            .Setup(mapper => mapper.Map<IEnumerable<PartnerDTO>>(It.IsAny<IEnumerable<Partner>>()))
            .Returns((object source) => ((IEnumerable<Partner>)source)
                .Select(partner => new PartnerDTO { Id = partner.Id }));

        // Act
        var result = await _handler.Handle(new GetPartnersByStreetcodeIdQuery(StreetcodeId), CancellationToken.None);

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Value.Select(partner => partner.Id).Should().Equal(1, 2);
    }

    [Fact]
    public async Task Handle_StreetcodeNotFound_ReturnsFailWithoutReadingPartners()
    {
        // Arrange
        const int missingId = StreetcodeId + 1;
        var expectedError = $"Cannot find any partners with corresponding streetcode id: {missingId}";
        var query = new GetPartnersByStreetcodeIdQuery(missingId);

        // Act
        var result = await _handler.Handle(query, CancellationToken.None);

        // Assert
        result.IsFailed.Should().BeTrue();
        result.Errors.Should().ContainSingle()
            .Which.Message.Should().Be(expectedError);
        _loggerMock.Verify(logger => logger.LogError(query, expectedError), Times.Once);
        _partnersRepositoryMock.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task Handle_RepositoryReturnsNull_ReturnsFailAndLogsError()
    {
        // Arrange
        var expectedError = $"Cannot find a partners by a streetcode id: {StreetcodeId}";
        var query = new GetPartnersByStreetcodeIdQuery(StreetcodeId);

        SetupPartners(null);

        // Act
        var result = await _handler.Handle(query, CancellationToken.None);

        // Assert
        result.IsFailed.Should().BeTrue();
        result.Errors.Should().ContainSingle()
            .Which.Message.Should().Be(expectedError);
        _loggerMock.Verify(logger => logger.LogError(query, expectedError), Times.Once);
    }

    private void SetupPartners(IEnumerable<Partner>? partners)
    {
        _partnersRepositoryMock
            .Setup(repository => repository.GetAllBySpecAsync(It.IsAny<ISpecification<Partner>>()))
            .ReturnsAsync((ISpecification<Partner> specification) =>
                partners is null ? null! : specification.Evaluate(partners));
    }
}
