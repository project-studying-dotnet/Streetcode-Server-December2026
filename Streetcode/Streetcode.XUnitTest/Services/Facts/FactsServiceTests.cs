using AutoMapper;
using FluentAssertions;
using Streetcode.BLL.DTO.Media.Images;
using Streetcode.BLL.DTO.Streetcode.TextContent.Fact;
using Streetcode.BLL.Enums;
using Streetcode.BLL.Mapping.Media.Images;
using Streetcode.BLL.Mapping.Streetcode.TextContent;
using Streetcode.BLL.Services.Facts;
using Streetcode.DAL.Entities.Streetcode;
using Xunit;

namespace Streetcode.XUnitTest.Services.Facts;

public class FactsServiceTests
{
    private readonly FactsService _service;

    public FactsServiceTests()
    {
        var mapper = new MapperConfiguration(config =>
        {
            config.AddProfile<FactProfile>();
            config.AddProfile<ImageProfile>();
            config.AddProfile<ImageDetailsProfile>();
        }).CreateMapper();

        _service = new FactsService(mapper);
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