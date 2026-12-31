using System.Linq.Expressions;
using AutoMapper;
using FluentAssertions;
using Microsoft.EntityFrameworkCore.Query;
using Moq;
using Streetcode.BLL.DTO.Partners;
using Streetcode.BLL.DTO.Streetcode;
using Streetcode.BLL.MediatR.Partners.Create;
using Streetcode.DAL.Entities.Partners;
using Streetcode.DAL.Entities.Streetcode;
using Streetcode.DAL.Repositories.Interfaces.Base;
using Xunit;

namespace Streetcode.XUnitTest.MediatR.Partners.Create;

public class CreatePartnerHandlerTests
{
    private readonly Mock<IRepositoryWrapper> _repositoryWrapperMock = new() { DefaultValue = DefaultValue.Mock };
    private readonly Mock<IMapper> _mapperMock = new();
    private readonly Partner _partner = new() { Id = 5, Title = "SoftServe" };
    private readonly CreatePartnerQuery _query = new(new CreatePartnerDTO
    {
        Title = "SoftServe",
        Streetcodes = new List<StreetcodeShortDTO> { new() { Id = 7 } },
    });

    private readonly CreatePartnerHandler _handler;

    public CreatePartnerHandlerTests()
    {
        _mapperMock.Setup(mapper => mapper.Map<Partner>(_query.newPartner)).Returns(_partner);
        _repositoryWrapperMock
            .Setup(wrapper => wrapper.PartnersRepository.CreateAsync(_partner))
            .ReturnsAsync(_partner);
        _handler = new CreatePartnerHandler(_repositoryWrapperMock.Object, _mapperMock.Object);
    }

    [Fact]
    public async Task Handle_PartnerSaved_LinksStreetcodesAndReturnsMappedPartner()
    {
        // Arrange
        var linked = new StreetcodeContent { Id = 7 };
        var notLinked = new StreetcodeContent { Id = 8 };
        var partnerDto = new PartnerDTO { Id = 5 };
        _repositoryWrapperMock
            .Setup(wrapper => wrapper.StreetcodeRepository.GetAllAsync(
                It.IsAny<Expression<Func<StreetcodeContent, bool>>>(),
                It.IsAny<Func<IQueryable<StreetcodeContent>, IIncludableQueryable<StreetcodeContent, object>>>()))
            .ReturnsAsync((
                Expression<Func<StreetcodeContent, bool>> predicate,
                Func<IQueryable<StreetcodeContent>, IIncludableQueryable<StreetcodeContent, object>> _) =>
                new[] { linked, notLinked }.Where(predicate.Compile()).ToList());
        _mapperMock.Setup(mapper => mapper.Map<PartnerDTO>(_partner)).Returns(partnerDto);

        // Act
        var result = await _handler.Handle(_query, CancellationToken.None);

        // Assert
        result.Value.Should().BeSameAs(partnerDto);
        _partner.Streetcodes.Should().Equal(linked);
        _repositoryWrapperMock.Verify(wrapper => wrapper.SaveChanges(), Times.Exactly(2));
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
