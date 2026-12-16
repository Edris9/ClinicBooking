using ClinicBooking.SharedKernel;

namespace ClinicBooking.Domain.Journal;

public enum MedicationStatus
{
    Active,
    Discontinued,
    Completed
}

/// <summary>Medication order whose clinical content is immutable after creation.</summary>
public sealed class Medication : ClinicalRecord<Medication>
{
    private Medication(Guid patientId, Guid? visitId, string atcCode, string substance, string drugName,
        string strength, string form, string dose, string frequency, string route, DateOnly startDate,
        DateOnly? endDate, Guid? diagnosisId, string prescribedBy, MedicationStatus status,
        string? stopReason, string? nplId, DateTimeOffset createdAt, string createdBy)
        : this(Guid.NewGuid(), patientId, visitId, atcCode, substance, drugName, strength, form, dose,
            frequency, route, startDate, endDate, diagnosisId, prescribedBy, status, stopReason, nplId,
            createdAt, createdBy)
    { }

    private Medication(Guid id, Guid patientId, Guid? visitId, string atcCode, string substance,
        string drugName, string strength, string form, string dose, string frequency, string route,
        DateOnly startDate, DateOnly? endDate, Guid? diagnosisId, string prescribedBy,
        MedicationStatus status, string? stopReason, string? nplId, DateTimeOffset createdAt, string createdBy)
        : base(id, patientId, visitId, createdAt, createdBy)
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
        => Create(Guid.NewGuid(), patientId, visitId, atcCode, substance, drugName, strength, form, dose,
            frequency, route, startDate, endDate, diagnosisId, prescribedBy, status, stopReason, nplId,
            createdAt, createdBy);

    /// <summary>Creates a medication from a trusted import while preserving its source identifier.</summary>
    public static Result<Medication> Create(Guid id, Guid patientId, Guid? visitId, string? atcCode,
        string? substance, string? drugName, string? strength, string? form, string? dose,
        string? frequency, string? route, DateOnly startDate, DateOnly? endDate, Guid? diagnosisId,
        string? prescribedBy, MedicationStatus status, string? stopReason, string? nplId,
        DateTimeOffset createdAt, string? createdBy)
    {
        if (id == Guid.Empty || !ValidMetadata(patientId, visitId, createdAt, createdBy) ||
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

        return Result<Medication>.Success(new Medication(id, patientId, visitId, atcCode.Trim(), substance.Trim(),
            drugName.Trim(), strength.Trim(), form.Trim(), dose.Trim(), frequency.Trim(), route.Trim(), startDate,
            endDate, diagnosisId, prescribedBy.Trim(), status, stopReason, nplId, createdAt, createdBy!.Trim()));
    }

}
