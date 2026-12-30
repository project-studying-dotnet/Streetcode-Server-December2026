using Ardalis.Specification;
using FluentAssertions;
using Moq;
using Streetcode.BLL.Services.Text;
using Streetcode.DAL.Entities.Streetcode.TextContent;
using Streetcode.DAL.Repositories.Interfaces.Base;
using Streetcode.DAL.Repositories.Interfaces.Streetcode.TextContent;
using Xunit;

namespace Streetcode.XUnitTest.Services.Text;

public class AddTermsToTextServiceTests
{
    private readonly Mock<IRepositoryWrapper> _repositoryWrapperMock = new();
    private readonly Mock<ITermRepository> _termRepositoryMock = new();
    private readonly Mock<IRelatedTermRepository> _relatedTermRepositoryMock = new();
    private readonly AddTermsToTextService _service;

    public AddTermsToTextServiceTests()
    {
        _repositoryWrapperMock
            .Setup(wrapper => wrapper.TermRepository)
            .Returns(_termRepositoryMock.Object);
        _repositoryWrapperMock
            .Setup(wrapper => wrapper.RelatedTermRepository)
            .Returns(_relatedTermRepositoryMock.Object);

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

    [Fact]
    public async Task AddTermsTag_WordIsRelatedTerm_MarksOnlyFirstOccurrence()
    {
        // Arrange
        SetupRelatedTerms(new RelatedTerm
        {
            Word = "козак",
            TermId = 3,
            Term = new Term { Id = 3, Description = "Опис" },
        });

        // Act
        var result = await _service.AddTermsTag("Козак і козак");

        // Assert
        result.Should().Be("<Popover><Term>Козак</Term><Desc>Опис</Desc></Popover> і козак ");
    }

    [Fact]
    public async Task AddTermsTag_NoRelatedTerm_ReturnsWordsWithoutMarkup()
    {
        // Arrange
        SetupRelatedTerms();

        // Act
        var result = await _service.AddTermsTag("Козак");

        // Assert
        result.Should().Be("Козак ");
    }

    private void SetupRelatedTerms(params RelatedTerm[] relatedTerms)
    {
        _relatedTermRepositoryMock
            .Setup(repository => repository.GetFirstOrDefaultBySpecAsync(It.IsAny<ISpecification<RelatedTerm>>()))
            .ReturnsAsync((ISpecification<RelatedTerm> specification) =>
                specification.Evaluate(relatedTerms).FirstOrDefault());
    }
}
