using ClinicBooking.SharedKernel;

namespace ClinicBooking.Domain.Journal;

public enum DiagnosisStatus
{
    Suspected,
    Active,
    Resolved
}

/// <summary>Diagnosis whose clinical content is immutable after creation.</summary>
public sealed class Diagnosis : ClinicalRecord<Diagnosis>
{
    private Diagnosis(Guid patientId, Guid? visitId, string icd10Code, string description, string? snomedCode,
        DiagnosisStatus status, DateOnly? onsetDate, DateOnly? endDate, string diagnosedBy,
        string? notes, DateTimeOffset createdAt, string createdBy)
        : this(Guid.NewGuid(), patientId, visitId, icd10Code, description, snomedCode, status, onsetDate,
            endDate, diagnosedBy, notes, createdAt, createdBy)
    {
    }

    private Diagnosis(Guid id, Guid patientId, Guid? visitId, string icd10Code, string description,
        string? snomedCode, DiagnosisStatus status, DateOnly? onsetDate, DateOnly? endDate, string diagnosedBy,
        string? notes, DateTimeOffset createdAt, string createdBy)
        : base(id, patientId, visitId, createdAt, createdBy)
    {
        Icd10Code = icd10Code;
        Description = description;
        SnomedCode = snomedCode;
        Status = status;
        OnsetDate = onsetDate;
        EndDate = endDate;
        DiagnosedBy = diagnosedBy;
        Notes = notes;
    }

    public string Icd10Code { get; }
    public string Description { get; }
    public string? SnomedCode { get; }
    public DiagnosisStatus Status { get; }
    public DateOnly? OnsetDate { get; }
    public DateOnly? EndDate { get; }
    public string DiagnosedBy { get; }
    public string? Notes { get; }

    public static Result<Diagnosis> Create(Guid patientId, Guid? visitId, string? code,
        string? description, string? snomedCode, DiagnosisStatus status, DateOnly? onsetDate,
        DateOnly? endDate, string? diagnosedBy, string? notes, DateTimeOffset createdAt, string? createdBy)
        => Create(Guid.NewGuid(), patientId, visitId, code, description, snomedCode, status, onsetDate,
            endDate, diagnosedBy, notes, createdAt, createdBy);

    /// <summary>Creates a diagnosis from a trusted import while preserving its source identifier.</summary>
    public static Result<Diagnosis> Create(Guid id, Guid patientId, Guid? visitId, string? code,
        string? description, string? snomedCode, DiagnosisStatus status, DateOnly? onsetDate,
        DateOnly? endDate, string? diagnosedBy, string? notes, DateTimeOffset createdAt, string? createdBy)
    {
        if (id == Guid.Empty || !ValidMetadata(patientId, visitId, createdAt, createdBy) ||
            string.IsNullOrWhiteSpace(code) || string.IsNullOrWhiteSpace(description) ||
            string.IsNullOrWhiteSpace(diagnosedBy) || !Enum.IsDefined(status) ||
            (onsetDate.HasValue && endDate.HasValue && endDate < onsetDate))
        {
            return Result<Diagnosis>.Failure(new Error("Diagnosis.Invalid", "Diagnosen är ogiltig."));
        }

        return Result<Diagnosis>.Success(new Diagnosis(id, patientId, visitId, code.Trim(), description.Trim(),
            string.IsNullOrWhiteSpace(snomedCode) ? null : snomedCode.Trim(), status, onsetDate, endDate,
            diagnosedBy.Trim(), notes, createdAt, createdBy!.Trim()));
    }

}
