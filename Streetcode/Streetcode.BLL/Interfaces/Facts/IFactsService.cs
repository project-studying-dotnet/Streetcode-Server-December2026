using FluentResults;
using Streetcode.BLL.DTO.Streetcode.TextContent.Fact;
using Streetcode.DAL.Entities.Streetcode;

namespace Streetcode.BLL.Interfaces.Facts
{
    public interface IFactsService
    {
        Task<Result> ApplyChangesAsync(StreetcodeContent streetcode, IReadOnlyCollection<FactUpdateCreateDto> facts);
    }
}