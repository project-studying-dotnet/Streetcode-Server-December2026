using Ardalis.Specification;
using AutoMapper;
using FluentAssertions;
using Moq;
using Streetcode.BLL.DTO.Partners;
using Streetcode.BLL.Interfaces.Logging;
using Streetcode.BLL.MediatR.Partners.GetById;
using Streetcode.DAL.Entities.Partners;
using Streetcode.DAL.Repositories.Interfaces.Base;
using Streetcode.DAL.Repositories.Interfaces.Partners;
using Xunit;

namespace Streetcode.XUnitTest.MediatR.Partners.GetById;

public class GetPartnerByIdHandlerTests
{
    private const int PartnerId = 7;

    private readonly Mock<IRepositoryWrapper> _repositoryWrapperMock = new();
    private readonly Mock<IPartnersRepository> _partnersRepositoryMock = new();
    private readonly Mock<IMapper> _mapperMock = new();
    private readonly Mock<ILoggerService> _loggerMock = new();
    private readonly GetPartnerByIdHandler _handler;

    public GetPartnerByIdHandlerTests()
    {
        _repositoryWrapperMock
            .Setup(wrapper => wrapper.PartnersRepository)
            .Returns(_partnersRepositoryMock.Object);

        _handler = new GetPartnerByIdHandler(
            _repositoryWrapperMock.Object,
            _mapperMock.Object,
            _loggerMock.Object);
    }

    [Fact]
    public async Task Handle_PartnerExists_ReturnsOkWithMappedPartner()
    {
        // Arrange
        var partner = new Partner { Id = PartnerId };
        var partnerDto = new PartnerDTO { Id = PartnerId };

        SetupPartners(new Partner { Id = PartnerId + 1 }, partner);
        _mapperMock
            .Setup(mapper => mapper.Map<PartnerDTO>(partner))
            .Returns(partnerDto);

        // Act
        var result = await _handler.Handle(new GetPartnerByIdQuery(PartnerId), CancellationToken.None);

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Value.Should().BeSameAs(partnerDto);
    }

    [Fact]
    public async Task Handle_PartnerNotFound_ReturnsFailAndLogsError()
    {
        // Arrange
        var expectedError = $"Cannot find any partner with corresponding id: {PartnerId}";
        var query = new GetPartnerByIdQuery(PartnerId);

        SetupPartners(new Partner { Id = PartnerId + 1 });

        // Act
        var result = await _handler.Handle(query, CancellationToken.None);

        // Assert
        result.IsFailed.Should().BeTrue();
        result.Errors.Should().ContainSingle()
            .Which.Message.Should().Be(expectedError);
        _loggerMock.Verify(logger => logger.LogError(query, expectedError), Times.Once);
    }

    private void SetupPartners(params Partner[] partners)
    {
        _partnersRepositoryMock
            .Setup(repository => repository.GetFirstOrDefaultBySpecAsync(It.IsAny<ISpecification<Partner>>()))
            .ReturnsAsync((ISpecification<Partner> specification) =>
                specification.Evaluate(partners).FirstOrDefault());
    }
}
