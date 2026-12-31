using Ardalis.Specification;
using Streetcode.DAL.Entities.AdditionalContent;

namespace Streetcode.DAL.Specifications.Streetcode;

public class StreetcodeTagsByStreetcodeIdSpec : Specification<StreetcodeTagIndex>
{
    public StreetcodeTagsByStreetcodeIdSpec(int streetcodeId)
    {
        Query.Where(tagIndex => tagIndex.StreetcodeId == streetcodeId)
            .OrderBy(tagIndex => tagIndex.Index)
            .Include(tagIndex => tagIndex.Tag);
    }
}
