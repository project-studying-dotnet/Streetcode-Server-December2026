using Ardalis.Specification;

namespace Streetcode.DAL.Specifications.Streetcode;

public class PublishedStreetcodesWithImagesAndTagsSpec : PublishedStreetcodesSpec
{
    public PublishedStreetcodesWithImagesAndTagsSpec()
    {
        Query.Include(streetcode => streetcode.Images)
            .Include(streetcode => streetcode.Tags);
    }
}
