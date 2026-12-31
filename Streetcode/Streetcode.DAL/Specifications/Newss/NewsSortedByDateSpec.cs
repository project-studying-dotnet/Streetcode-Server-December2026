using Ardalis.Specification;

namespace Streetcode.DAL.Specifications.Newss;

public class NewsSortedByDateSpec : NewsWithImageSpec
{
    public NewsSortedByDateSpec()
    {
        Query.OrderByDescending(news => news.CreationDate);
    }
}
