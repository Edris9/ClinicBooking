using ClinicBooking.SharedKernel;

namespace ClinicBooking.Domain.Journal;

public enum DiagnosisStatus
{
    Suspected,
    Active,
    Resolved
}

/// <summary>Diagnosis whose clinical content is immutable after creation.</summary>
public sealed class Diagnosis : ClinicalRecord
{
    private Diagnosis(Guid patientId, Guid? visitId, string code, string description, string? snomedCode,
        DiagnosisStatus status, DateOnly? onsetDate, DateOnly? endDate, string diagnosedBy,
        string? notes, DateTimeOffset createdAt, string createdBy)
        : base(patientId, visitId, createdAt, createdBy)
    {
        Icd10Code = code;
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
    {
        if (!ValidMetadata(patientId, visitId, createdAt, createdBy) ||
            string.IsNullOrWhiteSpace(code) || string.IsNullOrWhiteSpace(description) ||
            string.IsNullOrWhiteSpace(diagnosedBy) || !Enum.IsDefined(status) ||
            (onsetDate.HasValue && endDate.HasValue && endDate < onsetDate))
        {
            return Result<Diagnosis>.Failure(new Error("Diagnosis.Invalid", "Diagnosen är ogiltig."));
        }

        return Result<Diagnosis>.Success(new Diagnosis(patientId, visitId, code.Trim(), description.Trim(),
            string.IsNullOrWhiteSpace(snomedCode) ? null : snomedCode.Trim(), status, onsetDate, endDate,
            diagnosedBy.Trim(), notes, createdAt, createdBy!.Trim()));
    }

    /// <summary>Links a new version while retaining the original clinical content.</summary>
    public Result ReplaceWith(Diagnosis replacement) =>
        replacement is null
            ? Result.Failure(new Error("Diagnosis.InvalidReplacement", "Ersättningspost saknas."))
            : MarkReplacedBy(replacement);
}
