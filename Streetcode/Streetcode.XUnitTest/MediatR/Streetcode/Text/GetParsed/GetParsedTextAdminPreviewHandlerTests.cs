using FluentAssertions;
using Moq;
using Streetcode.BLL.Interfaces.Text;
using Streetcode.BLL.MediatR.Streetcode.Text.GetParsed;
using Xunit;

namespace Streetcode.XUnitTest.MediatR.Streetcode.Text.GetParsed;

public class GetParsedTextAdminPreviewHandlerTests
{
    private const string TextToParse = "Text about a term";

    private readonly Mock<ITextService> _textServiceMock = new();
    private readonly GetParsedTextAdminPreviewHandler _handler;

    public GetParsedTextAdminPreviewHandlerTests()
    {
        _handler = new GetParsedTextAdminPreviewHandler(_textServiceMock.Object);
    }

    [Fact]
    public async Task Handle_TextParsed_ReturnsOkWithParsedText()
    {
        // Arrange
        const string parsedText = "Text about a <term>term</term>";

        _textServiceMock
            .Setup(service => service.AddTermsTag(TextToParse))
            .ReturnsAsync(parsedText);

        // Act
        var result = await _handler.Handle(
            new GetParsedTextForAdminPreviewCommand(TextToParse),
            CancellationToken.None);

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Value.Should().Be(parsedText);
        _textServiceMock.Verify(service => service.AddTermsTag(TextToParse), Times.Once);
    }
}
