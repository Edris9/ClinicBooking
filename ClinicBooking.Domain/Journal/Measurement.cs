using ClinicBooking.SharedKernel;

namespace ClinicBooking.Domain.Journal;

/// <summary>A clinical observation, retaining the original recorded value and unit.</summary>
public sealed class Measurement : ClinicalRecord<Measurement>
{
    private Measurement(Guid patientId, Guid? visitId, string typeCode, string typeDisplayText,
        string value, string unit, string? loincCode, string? referenceRange, DateTimeOffset measuredAt,
        DateTimeOffset createdAt, string createdBy)
        : this(Guid.NewGuid(), patientId, visitId, typeCode, typeDisplayText, value, unit, loincCode,
            referenceRange, measuredAt, createdAt, createdBy)
    { }

    private Measurement(Guid id, Guid patientId, Guid? visitId, string typeCode, string typeDisplayText,
        string value, string unit, string? loincCode, string? referenceRange, DateTimeOffset measuredAt,
        DateTimeOffset createdAt, string createdBy)
        : base(id, patientId, visitId, createdAt, createdBy)
    {
        TypeCode = typeCode;
        TypeDisplayText = typeDisplayText;
        Value = value;
        Unit = unit;
        LoincCode = loincCode;
        ReferenceRange = referenceRange;
        MeasuredAt = measuredAt;
    }

    public string TypeCode { get; }
    public string TypeDisplayText { get; }
    public string Value { get; }
    public string Unit { get; }
    public string? LoincCode { get; }
    public string? ReferenceRange { get; }
    public DateTimeOffset MeasuredAt { get; }

    public static Result<Measurement> Create(Guid patientId, Guid? visitId, string? type, string? value,
        string? unit, string? loincCode, string? referenceRange, DateTimeOffset measuredAt,
        DateTimeOffset createdAt, string? createdBy)
        => Create(Guid.NewGuid(), patientId, visitId, type, type, value, unit, loincCode, referenceRange,
            measuredAt, createdAt, createdBy);

    /// <summary>Creates a measurement with separately extensible source code and display text.</summary>
    public static Result<Measurement> Create(Guid id, Guid patientId, Guid? visitId, string? typeCode,
        string? typeDisplayText, string? value, string? unit, string? loincCode, string? referenceRange,
        DateTimeOffset measuredAt, DateTimeOffset createdAt, string? createdBy)
    {
        if (id == Guid.Empty || !ValidMetadata(patientId, visitId, createdAt, createdBy) ||
            string.IsNullOrWhiteSpace(typeCode) || string.IsNullOrWhiteSpace(typeDisplayText) ||
            string.IsNullOrWhiteSpace(value) || string.IsNullOrWhiteSpace(unit) ||
            measuredAt == default || measuredAt.Offset != TimeSpan.Zero)
        {
            return Result<Measurement>.Failure(new Error("Measurement.Invalid", "Mätvärdet är ogiltigt."));
        }

        return Result<Measurement>.Success(new Measurement(id, patientId, visitId, typeCode.Trim(),
            typeDisplayText.Trim(), value.Trim(), unit.Trim(), loincCode, referenceRange, measuredAt,
            createdAt, createdBy!.Trim()));
    }
}
