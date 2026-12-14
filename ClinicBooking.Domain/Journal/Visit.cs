using ClinicBooking.SharedKernel;

namespace ClinicBooking.Domain.Journal;

public enum VisitStatus
{
    Planned,
    InProgress,
    Completed,
    Cancelled
}

/// <summary>A clinical encounter for a patient.</summary>
public sealed class Visit : ClinicalRecord<Visit>
{
    private Visit(Guid patientId, string type, string reason, string? location, string practitionerId,
        DateTimeOffset start, DateTimeOffset? end, VisitStatus status, DateTimeOffset createdAt, string createdBy)
        : base(patientId, null, createdAt, createdBy)
    {
        Type = type;
        Reason = reason;
        Location = location;
        PractitionerId = practitionerId;
        Start = start;
        End = end;
        Status = status;
    }

    public string Type { get; }
    public string Reason { get; }
    public string? Location { get; }
    public string PractitionerId { get; }
    public DateTimeOffset Start { get; }
    public DateTimeOffset? End { get; }
    public VisitStatus Status { get; }

    public static Result<Visit> Create(Guid patientId, string? type, string? reason, string? location,
        string? practitionerId, DateTimeOffset start, DateTimeOffset? end, VisitStatus status,
        DateTimeOffset createdAt, string? createdBy)
    {
        if (!ValidMetadata(patientId, null, createdAt, createdBy) || string.IsNullOrWhiteSpace(type) ||
            string.IsNullOrWhiteSpace(reason) || string.IsNullOrWhiteSpace(practitionerId) ||
            start == default || start.Offset != TimeSpan.Zero ||
            (end.HasValue && (end.Value.Offset != TimeSpan.Zero || end.Value < start)) ||
            !Enum.IsDefined(status))
        {
            return Result<Visit>.Failure(new Error("Visit.Invalid", "Besöket är ogiltigt."));
        }

        return Result<Visit>.Success(new Visit(patientId, type.Trim(), reason.Trim(), location,
            practitionerId.Trim(), start, end, status, createdAt, createdBy!.Trim()));
    }
}
