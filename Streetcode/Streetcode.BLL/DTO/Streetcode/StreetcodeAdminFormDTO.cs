using System.ComponentModel.DataAnnotations;
using Streetcode.DAL.Enums;

namespace Streetcode.BLL.DTO.Streetcode;

public class StreetcodeAdminFormDTO
{
    private DateTime? _eventEndOrPersonDeathDate;

    [Range(1, 9999)]
    public int Index { get; set; }

    [Required]
    [EnumDataType(typeof(StreetcodeType))]
    public StreetcodeType? StreetcodeType { get; set; }

    [Required]
    [MaxLength(100)]
    public string Title { get; set; } = string.Empty;

    [MaxLength(50)]
    public string? FirstName { get; set; }

    [MaxLength(50)]
    public string? LastName { get; set; }

    [MaxLength(33)]
    public string? Alias { get; set; }

    [Required]
    [MaxLength(100)]
    [RegularExpression("^[a-z0-9-]+$")]
    public string TransliterationUrl { get; set; } = string.Empty;

    [Required]
    public DateTime? EventStartOrPersonBirthDate { get; set; }

    public DateTime? EventEndOrPersonDeathDate
    {
        get => _eventEndOrPersonDeathDate;
        set
        {
            _eventEndOrPersonDeathDate = value;
            EndDateSpecified = true;
        }
    }

    [EnumDataType(typeof(StreetcodeDatePrecision))]
    public StreetcodeDatePrecision? StartDatePrecision { get; set; }

    [EnumDataType(typeof(StreetcodeDatePrecision))]
    public StreetcodeDatePrecision? EndDatePrecision { get; set; }

    [Required]
    [MaxLength(50)]
    public string DateString { get; set; } = string.Empty;

    public bool Publish { get; set; }

    public bool IsPublished { get; init; }

    // An omitted field preserves the stored date. Explicit null clears it.
    internal bool EndDateSpecified { get; private set; }
}
