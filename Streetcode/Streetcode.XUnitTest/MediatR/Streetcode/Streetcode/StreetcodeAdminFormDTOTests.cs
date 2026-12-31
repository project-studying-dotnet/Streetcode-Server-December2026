using System.ComponentModel.DataAnnotations;
using System.Globalization;
using FluentAssertions;
using Streetcode.BLL.DTO.Streetcode;
using Streetcode.DAL.Enums;
using Xunit;

namespace Streetcode.XUnitTest.MediatR.Streetcode.Streetcode;

[Trait("Feature", "Streetcode99")]
public class StreetcodeAdminFormDTOTests
{
    [Theory]
    [InlineData(1)]
    [InlineData(9999)]
    public void Validate_ValidEvent_AllowsBoundaryNumbersAndOmittedNames(int index)
    {
        StreetcodeAdminFormDTO form = StreetcodeTestData.Form();
        form.Index = index;
        form.StreetcodeType = StreetcodeType.Event;
        form.FirstName = null;
        form.LastName = null;
        form.TransliterationUrl = "event-1991";

        InvalidFields(form).Should().BeEmpty();
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(0)]
    [InlineData(10000)]
    public void Validate_OutOfRangeNumber_RejectsIndex(int index)
    {
        StreetcodeAdminFormDTO form = StreetcodeTestData.Form();
        form.Index = index;

        InvalidFields(form).Should().Equal(nameof(form.Index));
    }

    [Theory]
    [InlineData(null)]
    [InlineData((StreetcodeType)2)]
    public void Validate_MissingOrUnknownType_RejectsType(StreetcodeType? type)
    {
        StreetcodeAdminFormDTO form = StreetcodeTestData.Form();
        form.StreetcodeType = type;

        InvalidFields(form).Should().Equal(nameof(form.StreetcodeType));
    }

    [Theory]
    [InlineData("")]
    [InlineData("  ")]
    [InlineData("Abc")]
    [InlineData("назва")]
    [InlineData("a/b")]
    [InlineData("a b")]
    [InlineData("a_b")]
    public void Validate_InvalidUrl_RejectsUrl(string url)
    {
        StreetcodeAdminFormDTO form = StreetcodeTestData.Form();
        form.TransliterationUrl = url;

        InvalidFields(form).Should().Equal(nameof(form.TransliterationUrl));
    }

    [Fact]
    public void Validate_EmptyTitleAndDates_ReportsAllRequiredFields()
    {
        StreetcodeAdminFormDTO form = StreetcodeTestData.Form();
        form.Title = " ";
        form.DateString = string.Empty;
        form.EventStartOrPersonBirthDate = null;

        InvalidFields(form).Should().BeEquivalentTo(
            nameof(form.Title), nameof(form.DateString), nameof(form.EventStartOrPersonBirthDate));
    }

    [Fact]
    public void Validate_PersonAtMaximumLengths_AcceptsForm()
    {
        StreetcodeAdminFormDTO form = StreetcodeTestData.Form();
        form.Title = new string('а', 100);
        form.FirstName = new string('а', 50);
        form.LastName = new string('а', 50);
        form.Alias = new string('а', 33);
        form.TransliterationUrl = new string('a', 100);
        form.DateString = new string('а', 50);

        InvalidFields(form).Should().BeEmpty();
    }

    [Fact]
    public void Validate_OverlongFields_ReportsEachField()
    {
        StreetcodeAdminFormDTO form = StreetcodeTestData.Form();
        form.Title = new string('а', 101);
        form.FirstName = new string('а', 51);
        form.LastName = new string('а', 51);
        form.Alias = new string('а', 34);
        form.TransliterationUrl = new string('a', 101);
        form.DateString = new string('а', 51);

        InvalidFields(form).Should().BeEquivalentTo(
            nameof(form.Title),
            nameof(form.FirstName),
            nameof(form.LastName),
            nameof(form.Alias),
            nameof(form.TransliterationUrl),
            nameof(form.DateString));
    }

    [Theory]
    [InlineData(1700, false)]
    [InlineData(1814, true)]
    [InlineData(1861, true)]
    [InlineData(null, true)]
    public void Validate_DateRange_ChecksEndDate(int? endYear, bool valid)
    {
        StreetcodeAdminFormDTO form = StreetcodeTestData.Form();
        form.EventStartOrPersonBirthDate = new DateTime(1814, 1, 1);
        form.EventEndOrPersonDeathDate = endYear.HasValue ? new DateTime(endYear.Value, 1, 1) : null;

        if (valid)
        {
            InvalidFields(form).Should().BeEmpty();
            return;
        }

        InvalidFields(form).Should().Equal(nameof(form.EventEndOrPersonDeathDate));
    }

    [Theory]
    [InlineData("1814-05-15", StreetcodeDatePrecision.Day, "1814-01-01", StreetcodeDatePrecision.Year, true)]
    [InlineData("1917-03-15", StreetcodeDatePrecision.Day, "1917-03-01", StreetcodeDatePrecision.Month, true)]
    [InlineData("1917-03-15", StreetcodeDatePrecision.Month, "1917-03-01", StreetcodeDatePrecision.Day, true)]
    [InlineData("1917-03-15", StreetcodeDatePrecision.Day, "1917-02-01", StreetcodeDatePrecision.Month, false)]
    [InlineData("1814-05-15", StreetcodeDatePrecision.Day, "1813-01-01", StreetcodeDatePrecision.Year, false)]
    [InlineData("1917-03-15", StreetcodeDatePrecision.Day, "1917-03-01", StreetcodeDatePrecision.Day, false)]
    public void Validate_DateRange_UsesCoarserPrecision(
        string start,
        StreetcodeDatePrecision startPrecision,
        string end,
        StreetcodeDatePrecision endPrecision,
        bool valid)
    {
        StreetcodeAdminFormDTO form = StreetcodeTestData.Form();
        form.EventStartOrPersonBirthDate = DateTime.ParseExact(start, "yyyy-MM-dd", CultureInfo.InvariantCulture);
        form.EventEndOrPersonDeathDate = DateTime.ParseExact(end, "yyyy-MM-dd", CultureInfo.InvariantCulture);
        form.StartDatePrecision = startPrecision;
        form.EndDatePrecision = endPrecision;

        InvalidFields(form).Should().Equal(valid ? Array.Empty<string>() : new[] { nameof(form.EventEndOrPersonDeathDate) });
    }

    private static IEnumerable<string> InvalidFields(StreetcodeAdminFormDTO form)
    {
        List<ValidationResult> errors = new();
        Validator.TryValidateObject(form, new ValidationContext(form), errors, validateAllProperties: true);
        return errors.SelectMany(error => error.MemberNames);
    }
}
