using Ardalis.Specification;

namespace Streetcode.DAL.Specifications.Streetcode;

public class StreetcodesCatalogPageSpec : PublishedStreetcodesWithImagesAndTagsSpec
{
    public StreetcodesCatalogPageSpec(int page, int count)
    {
        // The library ignores a negative Take, so without this the query would return all records.
        var pageSize = Math.Max(count, 0);

        Query.OrderBy(streetcode => streetcode.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize);
    }
}
