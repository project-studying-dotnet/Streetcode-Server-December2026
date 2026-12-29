using System.Linq.Expressions;
using AutoMapper;
using FluentAssertions;
using Microsoft.EntityFrameworkCore.Query;
using Moq;
using Streetcode.BLL.DTO.Partners;
using Streetcode.BLL.Interfaces.Logging;
using Streetcode.BLL.MediatR.Partners.Delete;
using Streetcode.DAL.Entities.Partners;
using Streetcode.DAL.Repositories.Interfaces.Base;
using Xunit;

namespace Streetcode.XUnitTest.MediatR.Partners.Delete;

public class DeletePartnerHandlerTests
{
    private readonly Mock<IRepositoryWrapper> _repositoryWrapperMock = new() { DefaultValue = DefaultValue.Mock };
    private readonly Mock<IMapper> _mapperMock = new();
    private readonly Mock<ILoggerService> _loggerMock = new();
    private readonly DeletePartnerQuery _query = new(5);
    private readonly DeletePartnerHandler _handler;

    public DeletePartnerHandlerTests()
    {
        _handler = new DeletePartnerHandler(
            _repositoryWrapperMock.Object,
            _mapperMock.Object,
            _loggerMock.Object);
    }

    [Fact]
    public async Task Handle_PartnerFound_DeletesPartner()
    {
        // Arrange
        var partner = new Partner { Id = 5 };
        var partnerDto = new PartnerDTO { Id = 5 };
        SetupPartner(partner);
        _mapperMock.Setup(mapper => mapper.Map<PartnerDTO>(partner)).Returns(partnerDto);

        // Act
        var result = await _handler.Handle(_query, CancellationToken.None);

        // Assert
        result.Value.Should().BeSameAs(partnerDto);
        _repositoryWrapperMock.Verify(wrapper => wrapper.PartnersRepository.Delete(partner), Times.Once);
        _repositoryWrapperMock.Verify(wrapper => wrapper.SaveChanges(), Times.Once);
    }

    [Fact]
    public async Task Handle_PartnerNotFound_ReturnsFailAndLogsError()
    {
        // Arrange
        const string expectedError = "No partner with such id";
        SetupPartner(null);

        // Act
        var result = await _handler.Handle(_query, CancellationToken.None);

        // Assert
        result.Errors.Should().ContainSingle().Which.Message.Should().Be(expectedError);
        _loggerMock.Verify(logger => logger.LogError(_query, expectedError), Times.Once);
        _repositoryWrapperMock.Verify(wrapper => wrapper.SaveChanges(), Times.Never);
    }

    [Fact]
    public async Task Handle_SaveChangesThrows_PassesTheExceptionOn()
    {
        // Arrange
        SetupPartner(new Partner { Id = 5 });
        _repositoryWrapperMock
            .Setup(wrapper => wrapper.SaveChanges())
            .Throws(new InvalidOperationException("Database is unavailable"));

        // Act
        var act = () => _handler.Handle(_query, CancellationToken.None);

        // Assert
        await act.Should().ThrowAsync<InvalidOperationException>();
    }

    private void SetupPartner(Partner? partner)
    {
        _repositoryWrapperMock
            .Setup(wrapper => wrapper.PartnersRepository.GetFirstOrDefaultAsync(
                It.IsAny<Expression<Func<Partner, bool>>>(),
                It.IsAny<Func<IQueryable<Partner>, IIncludableQueryable<Partner, object>>>()))
            .ReturnsAsync(partner);
    }
}
