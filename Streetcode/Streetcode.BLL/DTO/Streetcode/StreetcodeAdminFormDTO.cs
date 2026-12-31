using System.ComponentModel.DataAnnotations;
using Streetcode.DAL.Enums;

namespace Streetcode.BLL.DTO.Streetcode;

public class StreetcodeAdminFormDTO : IValidatableObject
{
    internal const string InvalidDateRangeMessage = "The end date cannot be earlier than the start date.";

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

    protected virtual StreetcodeDatePrecision? StartPrecisionForValidation => StartDatePrecision;

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (IsEndDateBeforeStart(EventEndOrPersonDeathDate, StartPrecisionForValidation, EndDatePrecision))
        {
            yield return new ValidationResult(
                InvalidDateRangeMessage,
                new[] { nameof(EventEndOrPersonDeathDate) });
        }
    }

    internal bool IsEndDateBeforeStart(
        DateTime? endDate,
        StreetcodeDatePrecision? startPrecision,
        StreetcodeDatePrecision? endPrecision)
    {
        if (EventStartOrPersonBirthDate is not DateTime start || endDate is not DateTime end)
        {
            return false;
        }

        var precision = (StreetcodeDatePrecision)Math.Max(
            (byte)(startPrecision ?? StreetcodeDatePrecision.Day),
            (byte)(endPrecision ?? StreetcodeDatePrecision.Day));
        return AtPrecision(end, precision) < AtPrecision(start, precision);
    }

    private static DateOnly AtPrecision(DateTime date, StreetcodeDatePrecision precision) => precision switch
    {
        StreetcodeDatePrecision.Year => new DateOnly(date.Year, 1, 1),
        StreetcodeDatePrecision.Month => new DateOnly(date.Year, date.Month, 1),
        _ => DateOnly.FromDateTime(date),
    };
}
