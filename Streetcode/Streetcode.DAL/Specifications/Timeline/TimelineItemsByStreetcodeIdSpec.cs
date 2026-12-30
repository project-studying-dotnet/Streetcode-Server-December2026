using Ardalis.Specification;

namespace Streetcode.DAL.Specifications.Timeline;

public class TimelineItemsByStreetcodeIdSpec : TimelineItemWithContextsSpec
{
    public TimelineItemsByStreetcodeIdSpec(int streetcodeId)
    {
        Query.Where(item => item.StreetcodeId == streetcodeId);
    }
}
