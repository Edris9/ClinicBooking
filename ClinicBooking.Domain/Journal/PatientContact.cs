namespace ClinicBooking.Domain.Journal;

/// <summary>Contact information for a journal patient.</summary>
public sealed record PatientContact(
    Address? RegisteredAddress,
    Address? PostalAddress,
    Address? TemporaryAddress,
    string? MobilePhone,
    string? HomePhone,
    string? WorkPhone,
    string? Email,
    string? PreferredContactMethod,
    bool MayLeaveMessage,
    string? UnstructuredAddress = null)
{
    private PatientContact() : this(null, null, null, null, null, null, null, null, false, null) { }
}
