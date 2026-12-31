using Ardalis.Specification;

namespace Streetcode.DAL.Specifications.Media;

public class ImagesByStreetcodeIdSpec : ImageWithDetailsSpec
{
    public ImagesByStreetcodeIdSpec(int streetcodeId)
    {
        Query.Where(image => image.Streetcodes.Any(streetcode => streetcode.Id == streetcodeId));
    }
}
