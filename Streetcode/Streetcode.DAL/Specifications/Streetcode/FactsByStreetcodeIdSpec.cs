using Ardalis.Specification;
using Streetcode.DAL.Entities.Streetcode.TextContent;

namespace Streetcode.DAL.Specifications.Streetcode;

public class FactsByStreetcodeIdSpec : Specification<Fact>
{
    public FactsByStreetcodeIdSpec(int streetcodeId)
    {
        Query.Where(fact => fact.StreetcodeId == streetcodeId)
            .OrderBy(fact => fact.Index)
            .Include(fact => fact.Image)
            .ThenInclude(image => image!.ImageDetails);
    }
}
