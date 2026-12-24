using AutoMapper;
using FluentResults;
using Streetcode.BLL.DTO.Streetcode.TextContent.Fact;
using Streetcode.BLL.Enums;
using Streetcode.BLL.Interfaces.Facts;
using Streetcode.DAL.Entities.Streetcode;
using Streetcode.DAL.Entities.Streetcode.TextContent;

namespace Streetcode.BLL.Services.Facts
{
    public class FactsService : IFactsService
    {
        private readonly IMapper _mapper;

        public FactsService(IMapper mapper)
        {
            _mapper = mapper;
        }

        public Task<Result> ApplyChangesAsync(StreetcodeContent streetcode, IEnumerable<FactUpdateCreateDto> facts)
        {
            foreach (var factDto in facts)
            {
                switch (factDto.ModelState)
                {
                    case ModelState.Created:
                        AddFact(streetcode, factDto);
                        break;
                }
            }

            return Task.FromResult(Result.Ok());
        }

        private void AddFact(StreetcodeContent streetcode, FactUpdateCreateDto factDto)
        {
            var fact = _mapper.Map<Fact>(factDto);
            fact.Image = null;

            streetcode.Facts.Add(fact);
        }
    }
}