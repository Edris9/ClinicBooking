using ClinicBooking.SharedKernel;

namespace ClinicBooking.Domain.Journal;

public enum AllergyStatus
{
    Active,
    Inactive,
    EnteredInError
}

/// <summary>Patient allergy or intolerance.</summary>
public sealed class Allergy : ClinicalRecord<Allergy>
{
    private Allergy(Guid patientId, Guid? visitId, string substance, string? code, string reaction,
        string? severity, AllergyStatus status, DateOnly notedDate, DateTimeOffset createdAt, string createdBy)
        : base(patientId, visitId, createdAt, createdBy)
    {
        Substance = substance;
        Code = code;
        Reaction = reaction;
        Severity = severity;
        Status = status;
        NotedDate = notedDate;
    }

    public string Substance { get; }
    public string? Code { get; }
    public string Reaction { get; }
    public string? Severity { get; }
    public AllergyStatus Status { get; }
    public DateOnly NotedDate { get; }

    public static Result<Allergy> Create(Guid patientId, Guid? visitId, string? substance, string? code,
        string? reaction, string? severity, AllergyStatus status, DateOnly notedDate,
        DateTimeOffset createdAt, string? createdBy)
    {
        if (!ValidMetadata(patientId, visitId, createdAt, createdBy) || string.IsNullOrWhiteSpace(substance) ||
            string.IsNullOrWhiteSpace(reaction) || notedDate == default || !Enum.IsDefined(status))
        {
            return Result<Allergy>.Failure(new Error("Allergy.Invalid", "Allergin är ogiltig."));
        }

        return Result<Allergy>.Success(new Allergy(patientId, visitId, substance.Trim(), code,
            reaction.Trim(), severity, status, notedDate, createdAt, createdBy!.Trim()));
    }
}
