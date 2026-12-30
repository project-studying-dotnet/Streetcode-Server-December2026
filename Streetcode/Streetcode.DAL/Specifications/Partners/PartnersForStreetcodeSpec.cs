using Ardalis.Specification;

namespace Streetcode.DAL.Specifications.Partners;

public class PartnersForStreetcodeSpec : PartnerWithSourceLinksSpec
{
    public PartnersForStreetcodeSpec(int streetcodeId)
    {
        Query.Where(partner => partner.IsVisibleEverywhere
            || partner.Streetcodes.Any(streetcode => streetcode.Id == streetcodeId));
    }
}
