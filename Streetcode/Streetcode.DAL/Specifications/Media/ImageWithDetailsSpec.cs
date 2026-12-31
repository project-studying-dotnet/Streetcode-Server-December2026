using Ardalis.Specification;
using Streetcode.DAL.Entities.Media.Images;

namespace Streetcode.DAL.Specifications.Media;

public class ImageWithDetailsSpec : Specification<Image>
{
    public ImageWithDetailsSpec()
    {
        Query.Include(image => image.ImageDetails);
    }
}
