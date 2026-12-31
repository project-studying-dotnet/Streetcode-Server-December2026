using Ardalis.Specification;
using Streetcode.DAL.Entities.Streetcode.TextContent;

namespace Streetcode.DAL.Specifications.Streetcode;

public class RelatedTermByTermIdAndWordSpec : Specification<RelatedTerm>
{
    public RelatedTermByTermIdAndWordSpec(int termId, string word)
    {
        Query.Where(relatedTerm => relatedTerm.TermId == termId && relatedTerm.Word == word);
    }
}
