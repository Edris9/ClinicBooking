using ClinicBooking.SharedKernel;

namespace ClinicBooking.Domain.Journal;

/// <summary>Identifies a journal patient independently of the booking system.</summary>
public abstract class PatientIdentifier : ValueObject
{
    private protected PatientIdentifier() { }

    /// <summary>Identifier text in its normalized form.</summary>
    public abstract string Value { get; }
}
