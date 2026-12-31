using Ardalis.Specification;

namespace Streetcode.DAL.Specifications.Streetcode;

public class StreetcodesBySearchQuerySpec : PublishedStreetcodesSpec
{
    public StreetcodesBySearchQuerySpec(string searchQuery)
    {
        Query.Where(streetcode => streetcode.Title!.Contains(searchQuery)
            || (streetcode.Alias != null && streetcode.Alias.Contains(searchQuery))
            || streetcode.Teaser!.Contains(searchQuery));
    }
}
