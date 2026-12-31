using Ardalis.Specification;

namespace Streetcode.DAL.Specifications.Streetcode;

public class RelatedTermsByTermIdSpec : RelatedTermWithTermSpec
{
    public RelatedTermsByTermIdSpec(int termId)
    {
        Query.Where(relatedTerm => relatedTerm.TermId == termId);
    }
}
