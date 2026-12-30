using Ardalis.Specification;

namespace Streetcode.DAL.Specifications.Streetcode;

public class RelatedFiguresByIdsSpec : PublishedStreetcodesSpec
{
    public RelatedFiguresByIdsSpec(IQueryable<int> ids)
    {
        Query.Where(streetcode => ids.Any(id => id == streetcode.Id))
            .Include(streetcode => streetcode.Images)
            .ThenInclude(image => image.ImageDetails)
            .Include(streetcode => streetcode.Tags);
    }
}
