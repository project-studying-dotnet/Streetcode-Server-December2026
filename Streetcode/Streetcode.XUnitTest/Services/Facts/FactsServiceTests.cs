using System.Linq.Expressions;
using AutoMapper;
using FluentAssertions;
using Microsoft.EntityFrameworkCore.Query;
using Moq;
using Streetcode.BLL.DTO.Media.Images;
using Streetcode.BLL.DTO.Streetcode.TextContent.Fact;
using Streetcode.BLL.Enums;
using Streetcode.BLL.Mapping.Media.Images;
using Streetcode.BLL.Mapping.Streetcode.TextContent;
using Streetcode.BLL.Services.Facts;
using Streetcode.DAL.Entities.Streetcode;
using Streetcode.DAL.Repositories.Interfaces.Base;
using Streetcode.DAL.Repositories.Interfaces.Streetcode.TextContent;
using Xunit;
using FactEntity = Streetcode.DAL.Entities.Streetcode.TextContent.Fact;

namespace Streetcode.XUnitTest.Services.Facts;

public class FactsServiceTests
{
    private readonly Mock<IRepositoryWrapper> _repositoryWrapperMock = new();
    private readonly Mock<IFactRepository> _factRepositoryMock = new();
    private readonly List<FactEntity> _savedFacts = new();
    private readonly FactsService _service;

    public FactsServiceTests()
    {
        _repositoryWrapperMock
            .Setup(wrapper => wrapper.FactRepository)
            .Returns(_factRepositoryMock.Object);

        _factRepositoryMock
            .Setup(repository => repository.GetAllAsync(
                It.IsAny<Expression<Func<FactEntity, bool>>>(),
                It.IsAny<Func<IQueryable<FactEntity>, IIncludableQueryable<FactEntity, object>>>()))
            .ReturnsAsync((
                    Expression<Func<FactEntity, bool>> predicate,
                    Func<IQueryable<FactEntity>, IIncludableQueryable<FactEntity, object>> _) =>
                _savedFacts.Where(predicate.Compile()).ToList());

        var mapper = new MapperConfiguration(config =>
        {
            config.AddProfile<FactProfile>();
            config.AddProfile<ImageProfile>();
            config.AddProfile<ImageDetailsProfile>();
        }).CreateMapper();

        _service = new FactsService(_repositoryWrapperMock.Object, mapper);
    }

    [Fact]
    public async Task ApplyChangesAsync_CreatedFact_AddsItToStreetcode()
    {
        // Arrange
        var streetcode = new StreetcodeContent();
        var factDto = CreateFactDto(ModelState.Created);

        // Act
        var result = await _service.ApplyChangesAsync(streetcode, new[] { factDto });

        // Assert
        result.IsSuccess.Should().BeTrue();
        var fact = streetcode.Facts.Should().ContainSingle().Subject;
        fact.Title.Should().Be(factDto.Title);
        fact.FactContent.Should().Be(factDto.FactContent);
        fact.Index.Should().Be(factDto.Index);
        fact.ImageId.Should().Be(factDto.ImageId);
    }

    [Fact]
    public async Task ApplyChangesAsync_CreatedFactWithImage_KeepsOnlyImageId()
    {
        // Arrange
        var streetcode = new StreetcodeContent();
        var factDto = CreateFactDto(ModelState.Created);
        factDto.Image = new ImageDTO { Id = 10, Base64 = "base64" };

        // Act
        await _service.ApplyChangesAsync(streetcode, new[] { factDto });

        // Assert
        var fact = streetcode.Facts.Should().ContainSingle().Subject;
        fact.ImageId.Should().Be(10);
        fact.Image.Should().BeNull();
    }

    [Fact]
    public async Task ApplyChangesAsync_NoFacts_LeavesStreetcodeUnchanged()
    {
        // Arrange
        var streetcode = new StreetcodeContent();

        // Act
        var result = await _service.ApplyChangesAsync(streetcode, Array.Empty<FactUpdateCreateDto>());

        // Assert
        result.IsSuccess.Should().BeTrue();
        streetcode.Facts.Should().BeEmpty();
    }

    [Fact]
    public async Task ApplyChangesAsync_UpdatedFact_ChangesSavedFact()
    {
        // Arrange
        var streetcode = new StreetcodeContent { Id = 1 };
        var savedFact = new FactEntity { Id = 5, StreetcodeId = 1, Title = "Old", Index = 1 };
        _savedFacts.Add(savedFact);
        var factDto = CreateFactDto(ModelState.Updated);
        factDto.Id = 5;
        factDto.Image = new ImageDTO { Id = 10, Base64 = "base64" };

        // Act
        var result = await _service.ApplyChangesAsync(streetcode, new[] { factDto });

        // Assert
        result.IsSuccess.Should().BeTrue();
        savedFact.Title.Should().Be(factDto.Title);
        savedFact.FactContent.Should().Be(factDto.FactContent);
        savedFact.Index.Should().Be(factDto.Index);
        savedFact.ImageId.Should().Be(10);
        savedFact.Image.Should().BeNull();
        savedFact.StreetcodeId.Should().Be(1);
        _factRepositoryMock.Verify(repository => repository.Update(savedFact), Times.Once);
    }

    [Fact]
    public async Task ApplyChangesAsync_UpdatedFactOfAnotherStreetcode_ReturnsError()
    {
        // Arrange
        var streetcode = new StreetcodeContent { Id = 1 };
        _savedFacts.Add(new FactEntity { Id = 5, StreetcodeId = 2 });
        var factDto = CreateFactDto(ModelState.Updated);
        factDto.Id = 5;

        // Act
        var result = await _service.ApplyChangesAsync(streetcode, new[] { factDto });

        // Assert
        result.IsFailed.Should().BeTrue();
        result.Errors.Should().ContainSingle()
            .Which.Message.Should().Be("Cannot find a fact with id: 5 in this streetcode");
        _factRepositoryMock.Verify(repository => repository.Update(It.IsAny<FactEntity>()), Times.Never);
    }

    private static FactUpdateCreateDto CreateFactDto(ModelState modelState)
    {
        return new FactUpdateCreateDto
        {
            ModelState = modelState,
            Title = "Title",
            FactContent = "Content",
            Index = 2,
            ImageId = 10,
        };
    }
}