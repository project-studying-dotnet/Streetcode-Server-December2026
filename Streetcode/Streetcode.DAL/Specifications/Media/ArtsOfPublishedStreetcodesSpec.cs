using Ardalis.Specification;
using Streetcode.DAL.Entities.Media.Images;
using Streetcode.DAL.Enums;

namespace Streetcode.DAL.Specifications.Media;

public class ArtsOfPublishedStreetcodesSpec : Specification<Art>
{
    public ArtsOfPublishedStreetcodesSpec()
    {
        Query.Where(art => art.StreetcodeArts.Any(link => link.Streetcode!.Status == StreetcodeStatus.Published))
            .Include(art => art.StreetcodeArts)
            .ThenInclude(link => link.Streetcode);
    }
}
