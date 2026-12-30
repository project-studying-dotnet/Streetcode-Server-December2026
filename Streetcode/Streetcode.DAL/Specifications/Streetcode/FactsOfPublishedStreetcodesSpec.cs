using Ardalis.Specification;
using Streetcode.DAL.Entities.Streetcode.TextContent;
using Streetcode.DAL.Enums;

namespace Streetcode.DAL.Specifications.Streetcode;

public class FactsOfPublishedStreetcodesSpec : Specification<Fact>
{
    public FactsOfPublishedStreetcodesSpec()
    {
        Query.Where(fact => fact.Streetcode!.Status == StreetcodeStatus.Published)
            .Include(fact => fact.Streetcode);
    }
}
