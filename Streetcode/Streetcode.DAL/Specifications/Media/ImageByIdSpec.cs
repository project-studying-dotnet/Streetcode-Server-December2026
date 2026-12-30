using Ardalis.Specification;

namespace Streetcode.DAL.Specifications.Media;

public class ImageByIdSpec : ImageWithDetailsSpec
{
    public ImageByIdSpec(int id)
    {
        Query.Where(image => image.Id == id);
    }
}
