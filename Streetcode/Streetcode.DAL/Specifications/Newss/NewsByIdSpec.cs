using Ardalis.Specification;

namespace Streetcode.DAL.Specifications.Newss;

public class NewsByIdSpec : NewsWithImageSpec
{
    public NewsByIdSpec(int id)
    {
        Query.Where(news => news.Id == id);
    }
}
