using FluentResults;
using Streetcode.BLL.DTO.Streetcode.TextContent.Fact;
using Streetcode.BLL.Interfaces.Facts;
using Streetcode.DAL.Entities.Streetcode;

namespace Streetcode.BLL.Services.Facts
{
    public class FactsService : IFactsService
    {
        public Task<Result> ApplyChangesAsync(StreetcodeContent streetcode, IEnumerable<FactUpdateCreateDto> facts)
        {
            return Task.FromResult(Result.Ok());
        }
    }
}