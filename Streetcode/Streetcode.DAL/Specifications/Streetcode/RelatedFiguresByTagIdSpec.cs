using Ardalis.Specification;

namespace Streetcode.DAL.Specifications.Streetcode;

public class RelatedFiguresByTagIdSpec : PublishedStreetcodesWithImagesAndTagsSpec
{
    public RelatedFiguresByTagIdSpec(int tagId)
    {
        Query.Where(streetcode => streetcode.Tags.Any(tag => tag.Id == tagId));
    }
}
