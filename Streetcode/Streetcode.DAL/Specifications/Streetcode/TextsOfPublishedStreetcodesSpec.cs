using Ardalis.Specification;
using Streetcode.DAL.Entities.Streetcode.TextContent;
using Streetcode.DAL.Enums;

namespace Streetcode.DAL.Specifications.Streetcode;

public class TextsOfPublishedStreetcodesSpec : Specification<Text>
{
    public TextsOfPublishedStreetcodesSpec()
    {
        Query.Where(text => text.Streetcode!.Status == StreetcodeStatus.Published)
            .Include(text => text.Streetcode);
    }
}
