using Ardalis.Specification;

namespace Streetcode.DAL.Specifications.Partners;

public class PartnerByIdSpec : PartnerWithSourceLinksSpec
{
    public PartnerByIdSpec(int id)
    {
        Query.Where(partner => partner.Id == id);
    }
}
