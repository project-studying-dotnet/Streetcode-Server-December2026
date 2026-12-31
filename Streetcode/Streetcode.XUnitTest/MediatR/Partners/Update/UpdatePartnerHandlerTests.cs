using System.Linq.Expressions;
using AutoMapper;
using FluentAssertions;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Query;
using Moq;
using Streetcode.BLL.DTO.Partners;
using Streetcode.BLL.DTO.Streetcode;
using Streetcode.BLL.MediatR.Partners.Update;
using Streetcode.DAL.Entities.Partners;
using Streetcode.DAL.Repositories.Interfaces.Base;
using Xunit;

namespace Streetcode.XUnitTest.MediatR.Partners.Update;

public class UpdatePartnerHandlerTests
{
    private readonly Mock<IRepositoryWrapper> _repositoryWrapperMock = new() { DefaultValue = DefaultValue.Mock };
    private readonly Mock<IMapper> _mapperMock = new();
    private readonly PartnerSourceLink _keptLink = new() { Id = 1, PartnerId = 5 };
    private readonly PartnerSourceLink _removedLink = new() { Id = 2, PartnerId = 5 };
    private readonly StreetcodePartner _keptStreetcode = new() { PartnerId = 5, StreetcodeId = 10 };
    private readonly StreetcodePartner _removedStreetcode = new() { PartnerId = 5, StreetcodeId = 11 };
    private readonly Partner _partner;
    private readonly UpdatePartnerQuery _query = new(new CreatePartnerDTO
    {
        Id = 5,
        Streetcodes = new List<StreetcodeShortDTO> { new() { Id = 10 }, new() { Id = 12 } },
    });

    private readonly UpdatePartnerHandler _handler;

    public UpdatePartnerHandlerTests()
    {
        _partner = new Partner { Id = 5, PartnerSourceLinks = new List<PartnerSourceLink> { _keptLink } };
        _mapperMock.Setup(mapper => mapper.Map<Partner>(_query.Partner)).Returns(_partner);
        _mapperMock.Setup(mapper => mapper.Map<PartnerDTO>(_partner)).Returns(new PartnerDTO { Id = 5 });
        _repositoryWrapperMock
            .Setup(wrapper => wrapper.PartnersRepository.Update(_partner))
            .Returns((EntityEntry<Partner>)null!);
        _repositoryWrapperMock
            .Setup(wrapper => wrapper.PartnerSourceLinkRepository.GetAllAsync(
                It.IsAny<Expression<Func<PartnerSourceLink, bool>>>(),
                It.IsAny<Func<IQueryable<PartnerSourceLink>, IIncludableQueryable<PartnerSourceLink, object>>>()))
            .ReturnsAsync(new[] { _keptLink, _removedLink });
        _repositoryWrapperMock
            .Setup(wrapper => wrapper.PartnerStreetcodeRepository.GetAllAsync(
                It.IsAny<Expression<Func<StreetcodePartner, bool>>>(),
                It.IsAny<Func<IQueryable<StreetcodePartner>, IIncludableQueryable<StreetcodePartner, object>>>()))
            .ReturnsAsync(new[] { _keptStreetcode, _removedStreetcode });
        _handler = new UpdatePartnerHandler(_repositoryWrapperMock.Object, _mapperMock.Object);
    }

    [Fact]
    public async Task Handle_PartnerUpdated_ReturnsPartnerWithStreetcodesFromRequest()
    {
        // Act
        var result = await _handler.Handle(_query, CancellationToken.None);

        // Assert
        result.Value.Id.Should().Be(5);
        result.Value.Streetcodes.Should().BeSameAs(_query.Partner.Streetcodes);
        _repositoryWrapperMock.Verify(wrapper => wrapper.PartnersRepository.Update(_partner), Times.Once);
        _repositoryWrapperMock.Verify(wrapper => wrapper.SaveChanges(), Times.Exactly(2));
    }

    [Fact]
    public async Task Handle_LinkIsNotInRequest_DeletesOnlyThatLink()
    {
        // Act
        await _handler.Handle(_query, CancellationToken.None);

        // Assert
        _repositoryWrapperMock.Verify(
            wrapper => wrapper.PartnerSourceLinkRepository.Delete(_removedLink), Times.Once);
        _repositoryWrapperMock.Verify(
            wrapper => wrapper.PartnerSourceLinkRepository.Delete(_keptLink), Times.Never);
    }

    [Fact]
    public async Task Handle_StreetcodesChanged_DeletesOldAndCreatesNewConnections()
    {
        // Act
        await _handler.Handle(_query, CancellationToken.None);

        // Assert
        _repositoryWrapperMock.Verify(
            wrapper => wrapper.PartnerStreetcodeRepository.Delete(_removedStreetcode), Times.Once);
        _repositoryWrapperMock.Verify(
            wrapper => wrapper.PartnerStreetcodeRepository.Delete(_keptStreetcode), Times.Never);
        _repositoryWrapperMock.Verify(
            wrapper => wrapper.PartnerStreetcodeRepository.Create(It.IsAny<StreetcodePartner>()), Times.Once);
        _repositoryWrapperMock.Verify(
            wrapper => wrapper.PartnerStreetcodeRepository.Create(
                It.Is<StreetcodePartner>(created => created.StreetcodeId == 12 && created.PartnerId == 5)),
            Times.Once);
    }

    [Fact]
    public async Task Handle_SaveChangesThrows_PassesTheExceptionOn()
    {
        // Arrange
        _repositoryWrapperMock
            .Setup(wrapper => wrapper.SaveChanges())
            .Throws(new InvalidOperationException("Database is unavailable"));

        // Act
        var act = () => _handler.Handle(_query, CancellationToken.None);

        // Assert
        await act.Should().ThrowAsync<InvalidOperationException>();
    }
}
