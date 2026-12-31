using Ardalis.Specification;

namespace Streetcode.DAL.Specifications.Newss;

public class NewsByUrlSpec : NewsWithImageSpec
{
    public NewsByUrlSpec(string url)
    {
        Query.Where(news => news.URL == url);
    }
}
