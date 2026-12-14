using ClinicBooking.SharedKernel;

namespace ClinicBooking.Domain.Journal;

/// <summary>Address shared by patient residence and contact details.</summary>
public sealed class Address : ValueObject
{
    private Address(string street, string? careOf, string postalCode, string city, string country)
    {
        Street = street;
        CareOf = careOf;
        PostalCode = postalCode;
        City = city;
        Country = country;
    }

    /// <summary>Street address.</summary>
    public string Street { get; }
    /// <summary>Optional care-of line.</summary>
    public string? CareOf { get; }
    /// <summary>Postal code in the address country.</summary>
    public string PostalCode { get; }
    /// <summary>City or locality.</summary>
    public string City { get; }
    /// <summary>Country name.</summary>
    public string Country { get; }

    /// <summary>Creates an address with the required fields, preserving international postal formats.</summary>
    public static Result<Address> Create(string? street, string? careOf, string? postalCode,
        string? city, string? country)
    {
        if (string.IsNullOrWhiteSpace(street) || string.IsNullOrWhiteSpace(postalCode) ||
            string.IsNullOrWhiteSpace(city) || string.IsNullOrWhiteSpace(country))
        {
            return Result<Address>.Failure(new Error("Address.Invalid", "Adressens obligatoriska fält saknas."));
        }

        return Result<Address>.Success(new Address(street.Trim(),
            string.IsNullOrWhiteSpace(careOf) ? null : careOf.Trim(),
            postalCode.Trim(), city.Trim(), country.Trim()));
    }

    /// <inheritdoc />
    protected override IEnumerable<object?> GetEqualityComponents()
    {
        yield return Street;
        yield return CareOf;
        yield return PostalCode;
        yield return City;
        yield return Country;
    }
}
