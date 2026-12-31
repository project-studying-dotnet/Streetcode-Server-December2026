using Ardalis.Specification;
using Streetcode.DAL.Entities.Streetcode.TextContent;

namespace Streetcode.DAL.Specifications.Streetcode;

public class RelatedTermWithTermSpec : Specification<RelatedTerm>
{
    public RelatedTermWithTermSpec()
    {
        Query.Include(relatedTerm => relatedTerm.Term);
    }
}
