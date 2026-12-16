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
        : this(Guid.NewGuid(), patientId, null, type, reason, location, practitionerId, start, end, status,
            createdAt, createdBy)
    { }

    private Visit(Guid id, Guid patientId, Guid? clinicId, string type, string reason, string? location,
        string practitionerId, DateTimeOffset start, DateTimeOffset? end, VisitStatus status,
        DateTimeOffset createdAt, string createdBy)
        : base(id, patientId, null, createdAt, createdBy)
    {
        ClinicId = clinicId;
        Type = type;
        Reason = reason;
        Location = location;
        PractitionerId = practitionerId;
        Start = start;
        End = end;
        Status = status;
    }

    public Guid? ClinicId { get; private set; }
    public string Type { get; private set; }
    public string Reason { get; private set; }
    public string? Location { get; private set; }
    public string PractitionerId { get; private set; }
    public DateTimeOffset Start { get; private set; }
    public DateTimeOffset? End { get; private set; }
    public VisitStatus Status { get; private set; }

    public static Result<Visit> Create(Guid patientId, string? type, string? reason, string? location,
        string? practitionerId, DateTimeOffset start, DateTimeOffset? end, VisitStatus status,
        DateTimeOffset createdAt, string? createdBy)
        => Create(Guid.NewGuid(), patientId, type, reason, location, practitionerId, start, end, status,
            createdAt, createdBy);

    /// <summary>Creates a visit from a trusted import while preserving its source identifier.</summary>
    public static Result<Visit> Create(Guid id, Guid patientId, string? type, string? reason, string? location,
        string? practitionerId, DateTimeOffset start, DateTimeOffset? end, VisitStatus status,
        DateTimeOffset createdAt, string? createdBy)
        => Create(id, patientId, null, type, reason, location, practitionerId, start, end, status,
            createdAt, createdBy);

    /// <summary>Creates an imported visit and preserves its clinic membership.</summary>
    public static Result<Visit> Create(Guid id, Guid patientId, Guid? clinicId, string? type, string? reason,
        string? location, string? practitionerId, DateTimeOffset start, DateTimeOffset? end,
        VisitStatus status, DateTimeOffset createdAt, string? createdBy)
    {
        if (id == Guid.Empty || !ValidMetadata(patientId, null, createdAt, createdBy) || string.IsNullOrWhiteSpace(type) ||
            clinicId == Guid.Empty ||
            string.IsNullOrWhiteSpace(reason) || string.IsNullOrWhiteSpace(practitionerId) ||
            start == default || start.Offset != TimeSpan.Zero ||
            (end.HasValue && (end.Value.Offset != TimeSpan.Zero || end.Value < start)) ||
            !Enum.IsDefined(status))
        {
            return Result<Visit>.Failure(new Error("Visit.Invalid", "Besöket är ogiltigt."));
        }

        return Result<Visit>.Success(new Visit(id, patientId, clinicId, type.Trim(), reason.Trim(), location,
            practitionerId.Trim(), start, end, status, createdAt, createdBy!.Trim()));
    }
}
