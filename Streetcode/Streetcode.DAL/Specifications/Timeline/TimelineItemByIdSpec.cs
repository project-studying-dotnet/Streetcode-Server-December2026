using Ardalis.Specification;

namespace Streetcode.DAL.Specifications.Timeline;

public class TimelineItemByIdSpec : TimelineItemWithContextsSpec
{
    public TimelineItemByIdSpec(int id)
    {
        Query.Where(item => item.Id == id);
    }
}
