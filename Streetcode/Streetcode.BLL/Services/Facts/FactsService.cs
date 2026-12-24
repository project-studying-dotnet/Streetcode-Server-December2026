using AutoMapper;
using FluentResults;
using Streetcode.BLL.DTO.Streetcode.TextContent.Fact;
using Streetcode.BLL.Enums;
using Streetcode.BLL.Interfaces.Facts;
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

        public async Task<Result> ApplyChangesAsync(StreetcodeContent streetcode, IEnumerable<FactUpdateCreateDto> facts)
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
                        var savedFact = savedFacts.FirstOrDefault(fact => fact.Id == factDto.Id);

                        if (savedFact is null)
                        {
                            return Result.Fail($"Cannot find a fact with id: {factDto.Id} in this streetcode");
                        }

                        UpdateFact(savedFact, factDto);
                        break;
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
            _mapper.Map(factDto, savedFact);
            savedFact.Image = null;

            _repositoryWrapper.FactRepository.Update(savedFact);
        }
    }
}