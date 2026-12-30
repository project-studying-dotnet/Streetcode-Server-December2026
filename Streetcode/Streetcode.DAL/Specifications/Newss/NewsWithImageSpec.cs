using Ardalis.Specification;
using Streetcode.DAL.Entities.News;

namespace Streetcode.DAL.Specifications.Newss;

public class NewsWithImageSpec : Specification<News>
{
    public NewsWithImageSpec()
    {
        Query.Include(news => news.Image);
    }
}
