using Ardalis.Specification;
using Streetcode.DAL.Entities.Timeline;

namespace Streetcode.DAL.Specifications.Timeline;

public class TimelineItemWithContextsSpec : Specification<TimelineItem>
{
    public TimelineItemWithContextsSpec()
    {
        Query.Include(item => item.HistoricalContextTimelines)
            .ThenInclude(link => link.HistoricalContext);
    }
}
