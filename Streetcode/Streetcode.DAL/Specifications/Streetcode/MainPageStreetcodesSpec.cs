using Ardalis.Specification;

namespace Streetcode.DAL.Specifications.Streetcode;

public class MainPageStreetcodesSpec : PublishedStreetcodesSpec
{
    public MainPageStreetcodesSpec()
    {
        Query.Include(streetcode => streetcode.Text)
            .Include(streetcode => streetcode.Images);
    }
}
