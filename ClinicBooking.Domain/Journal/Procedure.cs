using ClinicBooking.SharedKernel;

namespace ClinicBooking.Domain.Journal;

/// <summary>A recorded clinical procedure with a KVÅ code.</summary>
public sealed class Procedure : ClinicalRecord<Procedure>
{
    private Procedure(Guid patientId, Guid? visitId, string code, string description, string performedBy,
        DateTimeOffset performedAt, DateTimeOffset createdAt, string createdBy)
        : base(patientId, visitId, createdAt, createdBy)
    {
        Code = code;
        Description = description;
        PerformedBy = performedBy;
        PerformedAt = performedAt;
    }

    public string Code { get; }
    public string Description { get; }
    public string PerformedBy { get; }
    public DateTimeOffset PerformedAt { get; }

    public static Result<Procedure> Create(Guid patientId, Guid? visitId, string? code,
        string? description, string? performedBy, DateTimeOffset performedAt,
        DateTimeOffset createdAt, string? createdBy)
    {
        if (!ValidMetadata(patientId, visitId, createdAt, createdBy) ||
            string.IsNullOrWhiteSpace(code) || string.IsNullOrWhiteSpace(description) ||
            string.IsNullOrWhiteSpace(performedBy) || performedAt == default ||
            performedAt.Offset != TimeSpan.Zero)
        {
            return Result<Procedure>.Failure(new Error("Procedure.Invalid", "Åtgärden är ogiltig."));
        }

        return Result<Procedure>.Success(new Procedure(patientId, visitId, code.Trim(), description.Trim(),
            performedBy.Trim(), performedAt, createdAt, createdBy!.Trim()));
    }
}
