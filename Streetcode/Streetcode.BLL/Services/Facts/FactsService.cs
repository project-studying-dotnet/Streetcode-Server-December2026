using AutoMapper;
using FluentResults;
using Streetcode.BLL.DTO.Streetcode.TextContent.Fact;
using Streetcode.BLL.Enums;
using Streetcode.BLL.Interfaces.Facts;
using Streetcode.BLL.Interfaces.Logging;
using Streetcode.DAL.Entities.Media.Images;
using Streetcode.DAL.Entities.Streetcode;
using Streetcode.DAL.Entities.Streetcode.TextContent;
using Streetcode.DAL.Repositories.Interfaces.Base;

namespace Streetcode.BLL.Services.Facts
{
    public class FactsService : IFactsService
    {
        private static readonly string[] AllowedImageTypes = { "image/jpeg", "image/png", "image/webp" };

        private readonly IRepositoryWrapper _repositoryWrapper;
        private readonly IMapper _mapper;
        private readonly ILoggerService _logger;

        public FactsService(IRepositoryWrapper repositoryWrapper, IMapper mapper, ILoggerService logger)
        {
            _repositoryWrapper = repositoryWrapper;
            _mapper = mapper;
            _logger = logger;
        }

        public async Task<Result> ApplyChangesAsync(StreetcodeContent streetcode, IReadOnlyCollection<FactUpdateCreateDto> facts)
        {
            var imagesCheck = await CheckImagesAsync(facts);

            if (imagesCheck.IsFailed)
            {
                return imagesCheck;
            }

            var savedFacts = await _repositoryWrapper.FactRepository
                .GetAllAsync(fact => fact.StreetcodeId == streetcode.Id);

            var previousImageIds = savedFacts.Select(fact => fact.ImageId).ToList();

            foreach (var factDto in facts)
            {
                switch (factDto.ModelState)
                {
                    case ModelState.Created:
                        if (factDto.Id != 0)
                        {
                            return LogAndFail(factDto, $"A new fact cannot have an id, but got: {factDto.Id}");
                        }

                        AddFact(streetcode, factDto);
                        break;

                    case ModelState.Updated:
                    case ModelState.Deleted:
                        var savedFact = savedFacts.FirstOrDefault(fact => fact.Id == factDto.Id);

                        if (savedFact is null)
                        {
                            return LogAndFail(factDto, $"Cannot find a fact with id: {factDto.Id} in this streetcode");
                        }

                        if (factDto.ModelState == ModelState.Deleted)
                        {
                            _repositoryWrapper.FactRepository.Delete(savedFact);
                        }
                        else
                        {
                            UpdateFact(savedFact, factDto);
                        }

                        break;
                }
            }

            await SaveCaptionsAsync(facts);
            await DeleteUnusedImagesAsync(facts, previousImageIds);

            return Result.Ok();
        }

        private async Task<Result> CheckImagesAsync(IReadOnlyCollection<FactUpdateCreateDto> facts)
        {
            var factsWithImage = facts
                .Where(fact => fact.ModelState != ModelState.Deleted && fact.ImageId is not null)
                .ToList();

            if (factsWithImage.Count == 0)
            {
                return Result.Ok();
            }

            var imageIds = factsWithImage.Select(fact => fact.ImageId).ToList();
            var savedImages = await _repositoryWrapper.ImageRepository
                .GetAllAsync(image => imageIds.Contains(image.Id));

            foreach (var factDto in factsWithImage)
            {
                var image = savedImages.FirstOrDefault(image => image.Id == factDto.ImageId);

                if (image is null)
                {
                    return LogAndFail(factDto, $"Cannot find an image with id: {factDto.ImageId}");
                }

                if (!AllowedImageTypes.Contains(image.MimeType, StringComparer.OrdinalIgnoreCase))
                {
                    return LogAndFail(factDto, $"The image of a fact must be jpeg, png or webp, but got: {image.MimeType}");
                }
            }

            return Result.Ok();
        }

        private void AddFact(StreetcodeContent streetcode, FactUpdateCreateDto factDto)
        {
            var fact = _mapper.Map<Fact>(factDto);
            fact.Image = null;

            streetcode.Facts.Add(fact);
        }

        private void UpdateFact(Fact savedFact, FactUpdateCreateDto factDto)
        {
            // EF must know the old ImageId to update the fact before the old image is deleted.
            _repositoryWrapper.FactRepository.Attach(savedFact);

            _mapper.Map(factDto, savedFact);
            savedFact.Image = null;

            _repositoryWrapper.FactRepository.Update(savedFact);
        }

        private async Task SaveCaptionsAsync(IReadOnlyCollection<FactUpdateCreateDto> facts)
        {
            var factsWithCaption = facts
                .Where(fact => fact.ModelState != ModelState.Deleted
                               && fact.ImageId is not null
                               && fact.ImageDescription is not null)
                .DistinctBy(fact => fact.ImageId)
                .ToList();

            if (factsWithCaption.Count == 0)
            {
                return;
            }

            var imageIds = factsWithCaption.Select(fact => fact.ImageId).ToList();
            var savedDetails = await _repositoryWrapper.ImageDetailsRepository
                .GetAllAsync(details => imageIds.Contains(details.ImageId));

            foreach (var fact in factsWithCaption)
            {
                var details = savedDetails.FirstOrDefault(details => details.ImageId == fact.ImageId);

                if (details is null)
                {
                    await _repositoryWrapper.ImageDetailsRepository.CreateAsync(new ImageDetails
                    {
                        ImageId = fact.ImageId!.Value,
                        Alt = fact.ImageDescription,
                    });
                }
                else
                {
                    details.Alt = fact.ImageDescription;
                    _repositoryWrapper.ImageDetailsRepository.Update(details);
                }
            }
        }

        private async Task DeleteUnusedImagesAsync(IReadOnlyCollection<FactUpdateCreateDto> facts, IEnumerable<int?> previousImageIds)
        {
            var factIds = facts.Select(fact => fact.Id).ToList();

            var imageIdsInForm = facts
                .Where(fact => fact.ModelState != ModelState.Deleted)
                .Select(fact => fact.ImageId)
                .ToList();

            var imageIds = previousImageIds
                .Where(imageId => imageId is not null && !imageIdsInForm.Contains(imageId))
                .ToList();

            if (imageIds.Count == 0)
            {
                return;
            }

            var unusedImages = await _repositoryWrapper.ImageRepository
                .GetAllAsync(image => imageIds.Contains(image.Id)
                                      && image.Facts.All(fact => factIds.Contains(fact.Id))
                                      && !image.Streetcodes.Any()
                                      && !image.SourceLinkCategories.Any()
                                      && image.Art == null
                                      && image.Partner == null
                                      && image.News == null
                                      && image.TeamMember == null);

            _repositoryWrapper.ImageRepository.DeleteRange(unusedImages);
        }

        private Result LogAndFail(FactUpdateCreateDto factDto, string errorMsg)
        {
            _logger.LogError(factDto, errorMsg);
            return Result.Fail(errorMsg);
        }
    }
}
