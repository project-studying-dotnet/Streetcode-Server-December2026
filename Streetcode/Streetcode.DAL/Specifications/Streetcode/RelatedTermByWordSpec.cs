using Ardalis.Specification;

namespace Streetcode.DAL.Specifications.Streetcode;

public class RelatedTermByWordSpec : RelatedTermWithTermSpec
{
    public RelatedTermByWordSpec(string word)
    {
        var lowerCaseWord = word.ToLower();

        Query.Where(relatedTerm => relatedTerm.Word!.ToLower() == lowerCaseWord);
    }
}
