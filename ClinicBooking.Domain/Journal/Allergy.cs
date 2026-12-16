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
        : this(Guid.NewGuid(), patientId, visitId, substance, code, reaction, severity, status, notedDate,
            createdAt, createdBy)
    {
    }

    private Allergy(Guid id, Guid patientId, Guid? visitId, string substance, string? code, string reaction,
        string? severity, AllergyStatus status, DateOnly notedDate, DateTimeOffset createdAt, string createdBy)
        : base(id, patientId, visitId, createdAt, createdBy)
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
        => Create(Guid.NewGuid(), patientId, visitId, substance, code, reaction, severity, status, notedDate,
            createdAt, createdBy);

    /// <summary>Creates an allergy from a trusted import while preserving its source identifier.</summary>
    public static Result<Allergy> Create(Guid id, Guid patientId, Guid? visitId, string? substance, string? code,
        string? reaction, string? severity, AllergyStatus status, DateOnly notedDate,
        DateTimeOffset createdAt, string? createdBy)
    {
        if (id == Guid.Empty || !ValidMetadata(patientId, visitId, createdAt, createdBy) || string.IsNullOrWhiteSpace(substance) ||
            string.IsNullOrWhiteSpace(reaction) || notedDate == default || !Enum.IsDefined(status))
        {
            return Result<Allergy>.Failure(new Error("Allergy.Invalid", "Allergin är ogiltig."));
        }

        return Result<Allergy>.Success(new Allergy(id, patientId, visitId, substance.Trim(), code,
            reaction.Trim(), severity, status, notedDate, createdAt, createdBy!.Trim()));
    }
}
