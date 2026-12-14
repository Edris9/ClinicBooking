using ClinicBooking.SharedKernel;

namespace ClinicBooking.Domain.Journal;

public enum MedicationStatus
{
    Active,
    Discontinued,
    Completed
}

/// <summary>Medication order whose clinical content is immutable after creation.</summary>
public sealed class Medication : ClinicalRecord
{
    private Medication(Guid patientId, Guid? visitId, string atcCode, string substance, string drugName,
        string strength, string form, string dose, string frequency, string route, DateOnly startDate,
        DateOnly? endDate, Guid? diagnosisId, string prescribedBy, MedicationStatus status,
        string? stopReason, string? nplId, DateTimeOffset createdAt, string createdBy)
        : base(patientId, visitId, createdAt, createdBy)
    {
        AtcCode = atcCode;
        Substance = substance;
        DrugName = drugName;
        Strength = strength;
        Form = form;
        Dose = dose;
        Frequency = frequency;
        Route = route;
        StartDate = startDate;
        EndDate = endDate;
        DiagnosisId = diagnosisId;
        PrescribedBy = prescribedBy;
        Status = status;
        StopReason = stopReason;
        NplId = nplId;
    }

    public string AtcCode { get; }
    public string Substance { get; }
    public string DrugName { get; }
    public string Strength { get; }
    public string Form { get; }
    public string Dose { get; }
    public string Frequency { get; }
    public string Route { get; }
    public DateOnly StartDate { get; }
    public DateOnly? EndDate { get; }
    public Guid? DiagnosisId { get; }
    public string PrescribedBy { get; }
    public MedicationStatus Status { get; }
    public string? StopReason { get; }
    public string? NplId { get; }

    public static Result<Medication> Create(Guid patientId, Guid? visitId, string? atcCode,
        string? substance, string? drugName, string? strength, string? form, string? dose,
        string? frequency, string? route, DateOnly startDate, DateOnly? endDate, Guid? diagnosisId,
        string? prescribedBy, MedicationStatus status, string? stopReason, string? nplId,
        DateTimeOffset createdAt, string? createdBy)
    {
        if (!ValidMetadata(patientId, visitId, createdAt, createdBy) ||
            string.IsNullOrWhiteSpace(atcCode) || string.IsNullOrWhiteSpace(substance) ||
            string.IsNullOrWhiteSpace(drugName) || string.IsNullOrWhiteSpace(strength) ||
            string.IsNullOrWhiteSpace(form) || string.IsNullOrWhiteSpace(dose) ||
            string.IsNullOrWhiteSpace(frequency) || string.IsNullOrWhiteSpace(route) ||
            string.IsNullOrWhiteSpace(prescribedBy) || startDate == default ||
            (endDate.HasValue && endDate < startDate) || diagnosisId == Guid.Empty ||
            !Enum.IsDefined(status))
        {
            return Result<Medication>.Failure(new Error("Medication.Invalid", "Läkemedelsordinationen är ogiltig."));
        }

        return Result<Medication>.Success(new Medication(patientId, visitId, atcCode.Trim(), substance.Trim(),
            drugName.Trim(), strength.Trim(), form.Trim(), dose.Trim(), frequency.Trim(), route.Trim(), startDate,
            endDate, diagnosisId, prescribedBy.Trim(), status, stopReason, nplId, createdAt, createdBy!.Trim()));
    }

    /// <summary>Links a new version while retaining the original clinical content.</summary>
    public Result ReplaceWith(Medication replacement) =>
        replacement is null
            ? Result.Failure(new Error("Medication.InvalidReplacement", "Ersättningspost saknas."))
            : MarkReplacedBy(replacement);
}
