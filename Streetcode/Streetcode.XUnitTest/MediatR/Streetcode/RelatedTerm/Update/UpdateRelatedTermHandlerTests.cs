using AutoMapper;
using FluentAssertions;
using Moq;
using Streetcode.BLL.DTO.Streetcode.TextContent;
using Streetcode.BLL.MediatR.Streetcode.RelatedTerm.Update;
using Streetcode.DAL.Repositories.Interfaces.Base;
using Xunit;

namespace Streetcode.XUnitTest.MediatR.Streetcode.RelatedTerm.Update;

public class UpdateRelatedTermHandlerTests
{
    private readonly Mock<IMapper> _mapperMock = new();
    private readonly Mock<IRepositoryWrapper> _repositoryWrapperMock = new();
    private readonly UpdateRelatedTermHandler _handler;

    public UpdateRelatedTermHandlerTests()
    {
        _handler = new UpdateRelatedTermHandler(
            _mapperMock.Object,
            _repositoryWrapperMock.Object);
    }

    [Fact]
    public async Task Handle_WhenCalled_ThrowsNotImplementedException()
    {
        // Arrange
        var command = new UpdateRelatedTermCommand(1, new RelatedTermDTO { Id = 1, Word = "Термін", TermId = 1 });

        // Act
        var act = async () => await _handler.Handle(command, CancellationToken.None);

        // Assert
        await act.Should().ThrowAsync<NotImplementedException>();
    }
}