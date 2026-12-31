using System.Linq.Expressions;
using AutoMapper;
using FluentAssertions;
using Microsoft.EntityFrameworkCore.Query;
using Moq;
using Repositories.Interfaces;
using Streetcode.BLL.DTO.Media.Images;
using Streetcode.BLL.DTO.Streetcode.TextContent.Fact;
using Streetcode.BLL.Enums;
using Streetcode.BLL.Interfaces.Logging;
using Streetcode.BLL.Mapping.Media.Images;
using Streetcode.BLL.Mapping.Streetcode.TextContent;
using Streetcode.BLL.Services.Facts;
using Streetcode.DAL.Entities.Media.Images;
using Streetcode.DAL.Entities.Partners;
using Streetcode.DAL.Entities.Streetcode;
using Streetcode.DAL.Repositories.Interfaces.Base;
using Streetcode.DAL.Repositories.Interfaces.Media.Images;
using Streetcode.DAL.Repositories.Interfaces.Streetcode.TextContent;
using Xunit;
using FactEntity = Streetcode.DAL.Entities.Streetcode.TextContent.Fact;

namespace Streetcode.XUnitTest.Services.Facts;

public class FactsServiceTests
{
    private readonly Mock<IRepositoryWrapper> _repositoryWrapperMock = new();
    private readonly Mock<IFactRepository> _factRepositoryMock = new();
    private readonly List<FactEntity> _savedFacts = new();
    private readonly Mock<IImageDetailsRepository> _imageDetailsRepositoryMock = new();
    private readonly List<ImageDetails> _savedImageDetails = new();
    private readonly Mock<IImageRepository> _imageRepositoryMock = new();
    private readonly List<Image> _savedImages = new();
    private readonly Mock<ILoggerService> _loggerMock = new();
    private readonly FactsService _service;

    public FactsServiceTests()
    {
        _savedImages.Add(new Image { Id = 10, MimeType = "image/png" });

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

        _repositoryWrapperMock
            .Setup(wrapper => wrapper.ImageDetailsRepository)
            .Returns(_imageDetailsRepositoryMock.Object);

        _imageDetailsRepositoryMock
            .Setup(repository => repository.GetAllAsync(
                It.IsAny<Expression<Func<ImageDetails, bool>>>(),
                It.IsAny<Func<IQueryable<ImageDetails>, IIncludableQueryable<ImageDetails, object>>>()))
            .ReturnsAsync((
                    Expression<Func<ImageDetails, bool>> predicate,
                    Func<IQueryable<ImageDetails>, IIncludableQueryable<ImageDetails, object>> _) =>
                _savedImageDetails.Where(predicate.Compile()).ToList());

        _repositoryWrapperMock
            .Setup(wrapper => wrapper.ImageRepository)
            .Returns(_imageRepositoryMock.Object);

        _imageRepositoryMock
            .Setup(repository => repository.GetAllAsync(
                It.IsAny<Expression<Func<Image, bool>>>(),
                It.IsAny<Func<IQueryable<Image>, IIncludableQueryable<Image, object>>>()))
            .ReturnsAsync((
                    Expression<Func<Image, bool>> predicate,
                    Func<IQueryable<Image>, IIncludableQueryable<Image, object>> _) =>
                _savedImages.Where(predicate.Compile()).ToList());

        _imageRepositoryMock
            .Setup(repository => repository.DeleteRange(It.IsAny<IEnumerable<Image>>()))
            .Callback((IEnumerable<Image> images) => _savedImages.RemoveAll(image => images.Contains(image)));

        var mapper = new MapperConfiguration(config =>
        {
            config.AddProfile<FactProfile>();
            config.AddProfile<ImageProfile>();
            config.AddProfile<ImageDetailsProfile>();
        }).CreateMapper();

        _service = new FactsService(_repositoryWrapperMock.Object, mapper, _loggerMock.Object);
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

    [Fact]
    public async Task ApplyChangesAsync_ImageHasNoCaption_CreatesIt()
    {
        // Arrange
        var factDto = CreateFactDto(ModelState.Created);
        factDto.ImageDescription = "Caption";

        // Act
        await _service.ApplyChangesAsync(new StreetcodeContent(), new[] { factDto });

        // Assert
        _imageDetailsRepositoryMock.Verify(
            repository => repository.CreateAsync(It.Is<ImageDetails>(details =>
                details.ImageId == 10 && details.Alt == "Caption")),
            Times.Once);
    }

    [Theory]
    [InlineData("New caption")]
    [InlineData("")]
    public async Task ApplyChangesAsync_ImageHasCaption_ChangesIt(string caption)
    {
        // Arrange
        var savedDetails = new ImageDetails { Id = 3, ImageId = 10, Alt = "Old" };
        _savedImageDetails.Add(savedDetails);
        var factDto = CreateFactDto(ModelState.Created);
        factDto.ImageDescription = caption;

        // Act
        await _service.ApplyChangesAsync(new StreetcodeContent(), new[] { factDto });

        // Assert
        savedDetails.Alt.Should().Be(caption);
        _imageDetailsRepositoryMock.Verify(repository => repository.Update(savedDetails), Times.Once);
        _imageDetailsRepositoryMock.Verify(repository => repository.CreateAsync(It.IsAny<ImageDetails>()), Times.Never);
    }

    [Fact]
    public async Task ApplyChangesAsync_CaptionIsNull_KeepsSavedCaption()
    {
        // Arrange
        var savedDetails = new ImageDetails { Id = 3, ImageId = 10, Alt = "Old" };
        _savedImageDetails.Add(savedDetails);
        var factDto = CreateFactDto(ModelState.Created);
        factDto.ImageDescription = null;

        // Act
        await _service.ApplyChangesAsync(new StreetcodeContent(), new[] { factDto });

        // Assert
        savedDetails.Alt.Should().Be("Old");
        _imageDetailsRepositoryMock.Verify(repository => repository.Update(It.IsAny<ImageDetails>()), Times.Never);
    }

    [Fact]
    public async Task ApplyChangesAsync_TwoFactsWithSameImage_CreatesOneCaption()
    {
        // Arrange
        var firstFact = CreateFactDto(ModelState.Created);
        firstFact.ImageDescription = "Caption";
        var secondFact = CreateFactDto(ModelState.Created);
        secondFact.ImageDescription = "Caption";

        // Act
        await _service.ApplyChangesAsync(new StreetcodeContent(), new[] { firstFact, secondFact });

        // Assert
        _imageDetailsRepositoryMock.Verify(repository => repository.CreateAsync(It.IsAny<ImageDetails>()), Times.Once);
    }

    [Fact]
    public async Task ApplyChangesAsync_DeletedFact_DeletesFactAndItsImage()
    {
        // Arrange
        var savedFact = SaveFactWithImage();
        var factDto = CreateFactDto(ModelState.Deleted);
        factDto.Id = savedFact.Id;

        // Act
        var result = await _service.ApplyChangesAsync(new StreetcodeContent { Id = 1 }, new[] { factDto });

        // Assert
        result.IsSuccess.Should().BeTrue();
        _factRepositoryMock.Verify(repository => repository.Delete(savedFact), Times.Once);
        _savedImages.Should().BeEmpty();
    }

    [Fact]
    public async Task ApplyChangesAsync_ImageIsUsedByPartner_KeepsImage()
    {
        // Arrange
        var savedFact = SaveFactWithImage();
        savedFact.Image!.Partner = new Partner();
        var factDto = CreateFactDto(ModelState.Deleted);
        factDto.Id = savedFact.Id;

        // Act
        await _service.ApplyChangesAsync(new StreetcodeContent { Id = 1 }, new[] { factDto });

        // Assert
        _factRepositoryMock.Verify(repository => repository.Delete(savedFact), Times.Once);
        _savedImages.Should().ContainSingle();
    }

    [Fact]
    public async Task ApplyChangesAsync_ImageIsUsedByAnotherFactInForm_KeepsImage()
    {
        // Arrange
        var savedFact = SaveFactWithImage();
        var deletedFact = CreateFactDto(ModelState.Deleted);
        deletedFact.Id = savedFact.Id;
        var createdFact = CreateFactDto(ModelState.Created);

        // Act
        await _service.ApplyChangesAsync(new StreetcodeContent { Id = 1 }, new[] { deletedFact, createdFact });

        // Assert
        _savedImages.Should().ContainSingle();
    }

    [Fact]
    public async Task ApplyChangesAsync_DeletedFactOfAnotherStreetcode_ReturnsError()
    {
        // Arrange
        var savedFact = SaveFactWithImage();
        var factDto = CreateFactDto(ModelState.Deleted);
        factDto.Id = savedFact.Id;

        // Act
        var result = await _service.ApplyChangesAsync(new StreetcodeContent { Id = 2 }, new[] { factDto });

        // Assert
        result.IsFailed.Should().BeTrue();
        _factRepositoryMock.Verify(repository => repository.Delete(It.IsAny<FactEntity>()), Times.Never);
        _savedImages.Should().ContainSingle();
    }

    [Fact]
    public async Task ApplyChangesAsync_ImageIsReplaced_DeletesOldImage()
    {
        // Arrange
        var savedFact = SaveFactWithImage();
        var factDto = CreateFactDto(ModelState.Updated);
        factDto.Id = savedFact.Id;
        factDto.ImageId = 11;
        _savedImages.Add(new Image { Id = 11, MimeType = "image/png" });

        // Act
        await _service.ApplyChangesAsync(new StreetcodeContent { Id = 1 }, new[] { factDto });

        // Assert
        savedFact.ImageId.Should().Be(11);
        _savedImages.Should().ContainSingle().Which.Id.Should().Be(11);
    }

    [Fact]
    public async Task ApplyChangesAsync_CreatedFactHasId_ReturnsAndLogsError()
    {
        // Arrange
        const string errorMsg = "A new fact cannot have an id, but got: 5";
        var streetcode = new StreetcodeContent { Id = 1 };
        var factDto = CreateFactDto(ModelState.Created);
        factDto.Id = 5;

        // Act
        var result = await _service.ApplyChangesAsync(streetcode, new[] { factDto });

        // Assert
        result.Errors.Should().ContainSingle().Which.Message.Should().Be(errorMsg);
        streetcode.Facts.Should().BeEmpty();
        _loggerMock.Verify(logger => logger.LogError(factDto, errorMsg), Times.Once);
    }

    [Fact]
    public async Task ApplyChangesAsync_MixedFacts_AppliesEveryChange()
    {
        // Arrange
        var streetcode = new StreetcodeContent { Id = 1 };
        var factToDelete = SaveFactWithImage();
        var factToUpdate = new FactEntity { Id = 6, StreetcodeId = 1, Title = "Old" };
        _savedFacts.Add(factToUpdate);

        var createdDto = CreateFactDto(ModelState.Created);
        var updatedDto = CreateFactDto(ModelState.Updated);
        updatedDto.Id = factToUpdate.Id;
        var deletedDto = CreateFactDto(ModelState.Deleted);
        deletedDto.Id = factToDelete.Id;

        // Act
        var result = await _service.ApplyChangesAsync(streetcode, new[] { createdDto, updatedDto, deletedDto });

        // Assert
        result.IsSuccess.Should().BeTrue();
        streetcode.Facts.Should().ContainSingle();
        factToUpdate.Title.Should().Be(updatedDto.Title);
        _factRepositoryMock.Verify(repository => repository.Update(factToUpdate), Times.Once);
        _factRepositoryMock.Verify(repository => repository.Delete(factToDelete), Times.Once);
    }

    [Fact]
    public async Task ApplyChangesAsync_ReorderedFacts_SavesNewOrder()
    {
        // Arrange
        var firstFact = new FactEntity { Id = 5, StreetcodeId = 1, Index = 1 };
        var secondFact = new FactEntity { Id = 6, StreetcodeId = 1, Index = 2 };
        _savedFacts.AddRange(new[] { firstFact, secondFact });

        var firstDto = CreateFactDto(ModelState.Updated);
        firstDto.Id = firstFact.Id;
        firstDto.Index = 2;
        var secondDto = CreateFactDto(ModelState.Updated);
        secondDto.Id = secondFact.Id;
        secondDto.Index = 1;

        // Act
        await _service.ApplyChangesAsync(new StreetcodeContent { Id = 1 }, new[] { secondDto, firstDto });

        // Assert
        firstFact.Index.Should().Be(2);
        secondFact.Index.Should().Be(1);
    }

    [Theory]
    [InlineData("image/jpeg", true)]
    [InlineData("image/png", true)]
    [InlineData("image/webp", true)]
    [InlineData("image/gif", false)]
    public async Task ApplyChangesAsync_ImageFormat_AcceptsOnlyAllowedTypes(string mimeType, bool isValid)
    {
        // Arrange
        _savedImages.Single().MimeType = mimeType;
        var streetcode = new StreetcodeContent();

        // Act
        var result = await _service.ApplyChangesAsync(streetcode, new[] { CreateFactDto(ModelState.Created) });

        // Assert
        result.IsSuccess.Should().Be(isValid);
        streetcode.Facts.Should().HaveCount(isValid ? 1 : 0);
    }

    [Fact]
    public async Task ApplyChangesAsync_ImageDoesNotExist_ReturnsAndLogsError()
    {
        // Arrange
        const string errorMsg = "Cannot find an image with id: 99";
        var factDto = CreateFactDto(ModelState.Created);
        factDto.ImageId = 99;

        // Act
        var result = await _service.ApplyChangesAsync(new StreetcodeContent(), new[] { factDto });

        // Assert
        result.Errors.Should().ContainSingle().Which.Message.Should().Be(errorMsg);
        _loggerMock.Verify(logger => logger.LogError(factDto, errorMsg), Times.Once);
    }

    [Fact]
    public async Task ApplyChangesAsync_DeletedFactWithWrongImage_IgnoresImageFormat()
    {
        // Arrange
        var savedFact = SaveFactWithImage();
        savedFact.Image!.MimeType = "image/gif";
        var factDto = CreateFactDto(ModelState.Deleted);
        factDto.Id = savedFact.Id;

        // Act
        var result = await _service.ApplyChangesAsync(new StreetcodeContent { Id = 1 }, new[] { factDto });

        // Assert
        result.IsSuccess.Should().BeTrue();
    }

    private FactEntity SaveFactWithImage()
    {
        var image = _savedImages.Single();
        var fact = new FactEntity { Id = 5, StreetcodeId = 1, ImageId = 10, Image = image };
        image.Facts.Add(fact);
        _savedFacts.Add(fact);

        return fact;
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
