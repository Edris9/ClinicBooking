using System.Globalization;
using ClinicBooking.SharedKernel;

namespace ClinicBooking.Domain.Journal;

/// <summary>A validated Swedish personal or coordination number in twelve-digit form.</summary>
public sealed class PersonNumber : PatientIdentifier
{
    private PersonNumber(string value) => Value = value;

    /// <summary>The twelve digits, including century.</summary>
    public override string Value { get; }

    /// <summary>Validates the calendar date and Luhn checksum.</summary>
    public static Result<PersonNumber> Create(string? value)
    {
        if (value is null || value.Length != 12 || value.Any(c => c is < '0' or > '9'))
        {
            return Invalid();
        }

        var year = int.Parse(value.AsSpan(0, 4), CultureInfo.InvariantCulture);
        var month = int.Parse(value.AsSpan(4, 2), CultureInfo.InvariantCulture);
        var day = int.Parse(value.AsSpan(6, 2), CultureInfo.InvariantCulture);
        if (day > 60)
        {
            day -= 60;
        }

        if (year < 1 || month is < 1 or > 12 || day < 1 || day > DateTime.DaysInMonth(year, month))
        {
            return Invalid();
        }

        var sum = 0;
        for (var index = 2; index < 12; index++)
        {
            var digit = value[index] - '0';
            var product = digit * (index % 2 == 0 ? 2 : 1);
            sum += product / 10 + product % 10;
        }

        return sum % 10 == 0
            ? Result<PersonNumber>.Success(new PersonNumber(value))
            : Invalid();
    }

    /// <inheritdoc />
    protected override IEnumerable<object?> GetEqualityComponents()
    {
        yield return Value;
    }

    private static Result<PersonNumber> Invalid() =>
        Result<PersonNumber>.Failure(new Error("PersonNumber.Invalid", "Ogiltigt personnummer."));
}
