using ClinicBooking.SharedKernel;

namespace ClinicBooking.Domain.Journal;

public enum AuditOutcome
{
    Succeeded,
    Failed,
    Denied
}

/// <summary>Immutable audit event; persistence must enforce append-only access.</summary>
public sealed class AuditLog : Entity<Guid>
{
    private AuditLog(Guid patientId, string userId, string action, string resourceType,
        AuditOutcome outcome, DateTimeOffset occurredAt)
    {
        Id = Guid.NewGuid();
        PatientId = patientId;
        UserId = userId;
        Action = action;
        ResourceType = resourceType;
        Outcome = outcome;
        OccurredAt = occurredAt;
    }

    public Guid PatientId { get; }
    public string UserId { get; }
    public string Action { get; }
    public string ResourceType { get; }
    public AuditOutcome Outcome { get; }
    public DateTimeOffset OccurredAt { get; }

    public static Result<AuditLog> Create(Guid patientId, string? userId, string? action,
        string? resourceType, AuditOutcome outcome, DateTimeOffset occurredAt)
    {
        if (patientId == Guid.Empty || string.IsNullOrWhiteSpace(userId) ||
            string.IsNullOrWhiteSpace(action) || string.IsNullOrWhiteSpace(resourceType) ||
            !Enum.IsDefined(outcome) || occurredAt == default || occurredAt.Offset != TimeSpan.Zero)
        {
            return Result<AuditLog>.Failure(new Error("AuditLog.Invalid", "Logghändelsen är ogiltig."));
        }

        return Result<AuditLog>.Success(new AuditLog(patientId, userId.Trim(), action.Trim(),
            resourceType.Trim(), outcome, occurredAt));
    }
}
