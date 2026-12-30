using Ardalis.Specification;
using Streetcode.DAL.Entities.Streetcode;
using Streetcode.DAL.Enums;

namespace Streetcode.DAL.Specifications.Streetcode;

public class PublishedStreetcodesSpec : Specification<StreetcodeContent>
{
    public PublishedStreetcodesSpec()
    {
        Query.Where(streetcode => streetcode.Status == StreetcodeStatus.Published);
    }
}
