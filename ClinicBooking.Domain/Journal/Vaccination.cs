using ClinicBooking.SharedKernel;

namespace ClinicBooking.Domain.Journal;

/// <summary>Administered vaccine recorded for a patient.</summary>
public sealed class Vaccination : ClinicalRecord<Vaccination>
{
    private Vaccination(Guid patientId, Guid? visitId, string vaccine, string? code,
        string? dose, string administeredBy, DateTimeOffset administeredAt,
        DateTimeOffset createdAt, string createdBy) : base(patientId, visitId, createdAt, createdBy)
    {
        Vaccine = vaccine;
        Code = code;
        Dose = dose;
        AdministeredBy = administeredBy;
        AdministeredAt = administeredAt;
    }

    public string Vaccine { get; }
    public string? Code { get; }
    public string? Dose { get; }
    public string AdministeredBy { get; }
    public DateTimeOffset AdministeredAt { get; }

    public static Result<Vaccination> Create(Guid patientId, Guid? visitId, string? vaccine,
        string? code, string? dose, string? administeredBy, DateTimeOffset administeredAt,
        DateTimeOffset createdAt, string? createdBy)
    {
        if (!ValidMetadata(patientId, visitId, createdAt, createdBy) ||
            string.IsNullOrWhiteSpace(vaccine) || string.IsNullOrWhiteSpace(administeredBy) ||
            administeredAt == default || administeredAt.Offset != TimeSpan.Zero)
        {
            return Result<Vaccination>.Failure(new Error("Vaccination.Invalid", "Vaccinationen är ogiltig."));
        }

        return Result<Vaccination>.Success(new Vaccination(patientId, visitId, vaccine.Trim(),
            code, dose, administeredBy.Trim(), administeredAt, createdAt, createdBy!.Trim()));
    }
}
