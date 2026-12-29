using AutoMapper;
using FluentAssertions;
using Moq;
using Streetcode.BLL.DTO.AdditionalContent;
using Streetcode.BLL.DTO.AdditionalContent.Tag;
using Streetcode.BLL.MediatR.AdditionalContent.Tag.Create;
using Streetcode.DAL.Repositories.Interfaces.AdditionalContent;
using Streetcode.DAL.Repositories.Interfaces.Base;
using Xunit;
using TagEntity = Streetcode.DAL.Entities.AdditionalContent.Tag;

namespace Streetcode.XUnitTest.MediatR.AdditionalContent.Tag.Create;

public class CreateTagHandlerTests
{
    private readonly Mock<IRepositoryWrapper> _repositoryWrapperMock = new();
    private readonly Mock<ITagRepository> _tagRepositoryMock = new();
    private readonly Mock<IMapper> _mapperMock = new();
    private readonly CreateTagHandler _handler;

    public CreateTagHandlerTests()
    {
        _repositoryWrapperMock.Setup(wrapper => wrapper.TagRepository).Returns(_tagRepositoryMock.Object);
        _handler = new CreateTagHandler(_repositoryWrapperMock.Object, _mapperMock.Object);
    }

    [Fact]
    public async Task Handle_TagSaved_ReturnsMappedTag()
    {
        // Arrange
        var tag = new TagEntity { Id = 3, Title = "History" };
        var tagDto = new TagDTO { Id = 3, Title = "History" };
        _tagRepositoryMock
            .Setup(repository => repository.CreateAsync(It.Is<TagEntity>(entity => entity.Title == "History")))
            .ReturnsAsync(tag);
        _mapperMock.Setup(mapper => mapper.Map<TagDTO>(tag)).Returns(tagDto);

        // Act
        var result = await _handler.Handle(CreateQuery(), CancellationToken.None);

        // Assert
        result.Value.Should().BeSameAs(tagDto);
        _repositoryWrapperMock.Verify(wrapper => wrapper.SaveChanges(), Times.Once);
    }

    [Fact]
    public async Task Handle_SaveChangesThrows_PassesTheExceptionOn()
    {
        // Arrange
        _repositoryWrapperMock
            .Setup(wrapper => wrapper.SaveChanges())
            .Throws(new InvalidOperationException("Database is unavailable"));

        // Act
        var act = () => _handler.Handle(CreateQuery(), CancellationToken.None);

        // Assert
        await act.Should().ThrowAsync<InvalidOperationException>();
    }

    private static CreateTagQuery CreateQuery()
    {
        return new CreateTagQuery(new CreateTagDTO { Title = "History" });
    }
}
