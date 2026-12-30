using Ardalis.Specification;
using Streetcode.DAL.Entities.Partners;

namespace Streetcode.DAL.Specifications.Partners;

public class PartnerWithSourceLinksSpec : Specification<Partner>
{
    public PartnerWithSourceLinksSpec()
    {
        Query.Include(partner => partner.PartnerSourceLinks);
    }
}
