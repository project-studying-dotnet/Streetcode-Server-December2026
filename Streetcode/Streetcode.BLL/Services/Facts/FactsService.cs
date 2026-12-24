using AutoMapper;
using FluentResults;
using Streetcode.BLL.DTO.Streetcode.TextContent.Fact;
using Streetcode.BLL.Enums;
using Streetcode.BLL.Interfaces.Facts;
using Streetcode.DAL.Entities.Media.Images;
using Streetcode.DAL.Entities.Streetcode;
using Streetcode.DAL.Entities.Streetcode.TextContent;
using Streetcode.DAL.Repositories.Interfaces.Base;

namespace Streetcode.BLL.Services.Facts
{
    public class FactsService : IFactsService
    {
        private readonly IRepositoryWrapper _repositoryWrapper;
        private readonly IMapper _mapper;

        public FactsService(IRepositoryWrapper repositoryWrapper, IMapper mapper)
        {
            _repositoryWrapper = repositoryWrapper;
            _mapper = mapper;
        }

        public async Task<Result> ApplyChangesAsync(StreetcodeContent streetcode, IReadOnlyCollection<FactUpdateCreateDto> facts)
        {
            var savedFacts = await _repositoryWrapper.FactRepository
                .GetAllAsync(fact => fact.StreetcodeId == streetcode.Id);

            foreach (var factDto in facts)
            {
                switch (factDto.ModelState)
                {
                    case ModelState.Created:
                        AddFact(streetcode, factDto);
                        break;

                    case ModelState.Updated:
                    case ModelState.Deleted:
                        var savedFact = savedFacts.FirstOrDefault(fact => fact.Id == factDto.Id);

                        if (savedFact is null)
                        {
                            return Result.Fail($"Cannot find a fact with id: {factDto.Id} in this streetcode");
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
            await DeleteUnusedImagesAsync(facts, savedFacts);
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
                    _repositoryWrapper.ImageDetailsRepository.Create(new ImageDetails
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

        private async Task DeleteUnusedImagesAsync(IReadOnlyCollection<FactUpdateCreateDto> facts, IEnumerable<Fact> savedFacts)
        {
            var deletedFactIds = facts
                .Where(fact => fact.ModelState == ModelState.Deleted)
                .Select(fact => fact.Id)
                .ToList();

            var imageIdsInForm = facts
                .Where(fact => fact.ModelState != ModelState.Deleted)
                .Select(fact => fact.ImageId)
                .ToList();

            var imageIds = savedFacts
                .Where(fact => deletedFactIds.Contains(fact.Id)
                               && fact.ImageId is not null
                               && !imageIdsInForm.Contains(fact.ImageId))
                .Select(fact => fact.ImageId)
                .ToList();

            if (imageIds.Count == 0)
            {
                return;
            }

            var unusedImages = await _repositoryWrapper.ImageRepository
                .GetAllAsync(image => imageIds.Contains(image.Id)
                                      && image.Facts.All(fact => deletedFactIds.Contains(fact.Id))
                                      && !image.Streetcodes.Any()
                                      && !image.SourceLinkCategories.Any()
                                      && image.Art == null
                                      && image.Partner == null
                                      && image.News == null
                                      && image.TeamMember == null);

            _repositoryWrapper.ImageRepository.DeleteRange(unusedImages);
        }
    }
}