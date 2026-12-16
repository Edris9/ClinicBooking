using ClinicBooking.SharedKernel;

namespace ClinicBooking.Domain.Journal;

/// <summary>An explicitly assigned twelve-digit local reserve identifier.</summary>
public sealed class ReserveNumber : PatientIdentifier
{
    private ReserveNumber(string value) => Value = value;

    /// <inheritdoc />
    public override string Value { get; }

    /// <summary>Validates the local reserve identifier format without inferring a birth date.</summary>
    public static Result<ReserveNumber> Create(string? value)
    {
        if (value is null || value.Length != 12 || value.Any(c => c is < '0' or > '9'))
        {
            return Result<ReserveNumber>.Failure(new Error("ReserveNumber.Invalid", "Ogiltigt reservnummer."));
        }

        return Result<ReserveNumber>.Success(new ReserveNumber(value));
    }

    /// <inheritdoc />
    protected override IEnumerable<object?> GetEqualityComponents()
    {
        yield return Value;
    }
}
