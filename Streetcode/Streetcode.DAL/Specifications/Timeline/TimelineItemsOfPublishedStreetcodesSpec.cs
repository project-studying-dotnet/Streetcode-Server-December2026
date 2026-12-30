using Ardalis.Specification;
using Streetcode.DAL.Entities.Timeline;
using Streetcode.DAL.Enums;

namespace Streetcode.DAL.Specifications.Timeline;

public class TimelineItemsOfPublishedStreetcodesSpec : Specification<TimelineItem>
{
    public TimelineItemsOfPublishedStreetcodesSpec()
    {
        Query.Where(item => item.Streetcode!.Status == StreetcodeStatus.Published)
            .Include(item => item.Streetcode);
    }
}
