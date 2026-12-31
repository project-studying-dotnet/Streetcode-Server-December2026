using Ardalis.Specification;
using Streetcode.DAL.Entities.Streetcode;

namespace Streetcode.DAL.Specifications.Streetcode;

public class StreetcodeByIdSpec : Specification<StreetcodeContent>
{
    public StreetcodeByIdSpec(int id)
    {
        Query.Where(streetcode => streetcode.Id == id);
    }
}