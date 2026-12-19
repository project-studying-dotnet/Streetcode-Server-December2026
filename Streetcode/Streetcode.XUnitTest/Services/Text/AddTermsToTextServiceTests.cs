using FluentAssertions;
using Moq;
using Streetcode.BLL.Services.Text;
using Streetcode.DAL.Repositories.Interfaces.Base;
using Xunit;

namespace Streetcode.XUnitTest.Services.Text;

public class AddTermsToTextServiceTests
{
    private readonly Mock<IRepositoryWrapper> _repositoryWrapperMock = new();
    private readonly AddTermsToTextService _service;

    public AddTermsToTextServiceTests()
    {
        _service = new AddTermsToTextService(_repositoryWrapperMock.Object);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("\r\n\t")]
    public async Task AddTermsTag_TextIsNullOrWhiteSpace_ReturnsEmptyString(string? text)
    {
        // Act
        var result = await _service.AddTermsTag(text!);

        // Assert
        result.Should().BeEmpty();
        _repositoryWrapperMock.VerifyNoOtherCalls();
    }
}