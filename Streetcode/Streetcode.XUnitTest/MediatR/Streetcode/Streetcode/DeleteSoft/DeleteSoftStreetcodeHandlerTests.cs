using System.Linq.Expressions;
using FluentAssertions;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Query;
using Moq;
using Streetcode.BLL.Interfaces.Logging;
using Streetcode.BLL.MediatR.Streetcode.Streetcode.DeleteSoft;
using Streetcode.DAL.Entities.Streetcode;
using Streetcode.DAL.Enums;
using Streetcode.DAL.Repositories.Interfaces.Base;
using Xunit;

namespace Streetcode.XUnitTest.MediatR.Streetcode.Streetcode.DeleteSoft;

public class DeleteSoftStreetcodeHandlerTests
{
    private readonly Mock<IRepositoryWrapper> _repositoryWrapperMock = new() { DefaultValue = DefaultValue.Mock };
    private readonly Mock<ILoggerService> _loggerMock = new();
    private readonly DeleteSoftStreetcodeCommand _command = new(5);
    private readonly DeleteSoftStreetcodeHandler _handler;

    public DeleteSoftStreetcodeHandlerTests()
    {
        _handler = new DeleteSoftStreetcodeHandler(_repositoryWrapperMock.Object, _loggerMock.Object);
    }

    [Fact]
    public async Task Handle_StreetcodeFound_MarksItAsDeleted()
    {
        // Arrange
        var streetcode = new StreetcodeContent { Id = 5, Status = StreetcodeStatus.Published };
        SetupStreetcode(streetcode);
        _repositoryWrapperMock
            .Setup(wrapper => wrapper.StreetcodeRepository.Update(streetcode))
            .Returns((EntityEntry<StreetcodeContent>)null!);
        _repositoryWrapperMock.Setup(wrapper => wrapper.SaveChangesAsync()).ReturnsAsync(1);

        // Act
        var result = await _handler.Handle(_command, CancellationToken.None);

        // Assert
        result.IsSuccess.Should().BeTrue();
        streetcode.Status.Should().Be(StreetcodeStatus.Deleted);
    }

    [Fact]
    public async Task Handle_StreetcodeNotFound_ReturnsFailAndLogsError()
    {
        // Arrange
        const string expectedError = "Cannot find a streetcode with corresponding categoryId: 5";
        SetupStreetcode(null);

        // Act
        var result = await _handler.Handle(_command, CancellationToken.None);

        // Assert
        result.Errors.Should().ContainSingle().Which.Message.Should().Be(expectedError);
        _loggerMock.Verify(logger => logger.LogError(_command, expectedError), Times.Once);
        _repositoryWrapperMock.Verify(wrapper => wrapper.SaveChangesAsync(), Times.Never);
    }

    private void SetupStreetcode(StreetcodeContent? streetcode)
    {
        _repositoryWrapperMock
            .Setup(wrapper => wrapper.StreetcodeRepository.GetFirstOrDefaultAsync(
                It.IsAny<Expression<Func<StreetcodeContent, bool>>>(),
                It.IsAny<Func<IQueryable<StreetcodeContent>, IIncludableQueryable<StreetcodeContent, object>>>()))
            .ReturnsAsync(streetcode);
    }
}
