using ClinicBooking.SharedKernel;

namespace ClinicBooking.Domain.Journal;

/// <summary>A clinical observation, retaining the original recorded value and unit.</summary>
public sealed class Measurement : ClinicalRecord<Measurement>
{
    private Measurement(Guid patientId, Guid? visitId, string type, string value, string unit,
        string? loincCode, string? referenceRange, DateTimeOffset measuredAt,
        DateTimeOffset createdAt, string createdBy)
        : base(patientId, visitId, createdAt, createdBy)
    {
        Type = type;
        Value = value;
        Unit = unit;
        LoincCode = loincCode;
        ReferenceRange = referenceRange;
        MeasuredAt = measuredAt;
    }

    public string Type { get; }
    public string Value { get; }
    public string Unit { get; }
    public string? LoincCode { get; }
    public string? ReferenceRange { get; }
    public DateTimeOffset MeasuredAt { get; }

    public static Result<Measurement> Create(Guid patientId, Guid? visitId, string? type, string? value,
        string? unit, string? loincCode, string? referenceRange, DateTimeOffset measuredAt,
        DateTimeOffset createdAt, string? createdBy)
    {
        if (!ValidMetadata(patientId, visitId, createdAt, createdBy) || string.IsNullOrWhiteSpace(type) ||
            string.IsNullOrWhiteSpace(value) || string.IsNullOrWhiteSpace(unit) ||
            measuredAt == default || measuredAt.Offset != TimeSpan.Zero)
        {
            return Result<Measurement>.Failure(new Error("Measurement.Invalid", "Mätvärdet är ogiltigt."));
        }

        return Result<Measurement>.Success(new Measurement(patientId, visitId, type.Trim(), value.Trim(),
            unit.Trim(), loincCode, referenceRange, measuredAt, createdAt, createdBy!.Trim()));
    }
}
