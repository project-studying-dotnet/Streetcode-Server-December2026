using Streetcode.DAL.Enums;

namespace Streetcode.BLL.DTO.Streetcode;

public sealed class UpdateStreetcodeAdminFormDTO : StreetcodeAdminFormDTO
{
    // The handler validates with the stored precision when the request omits it.
    // Until then, only reject ranges reversed even at year precision.
    protected override StreetcodeDatePrecision? StartPrecisionForValidation =>
        StartDatePrecision ?? StreetcodeDatePrecision.Year;
}
