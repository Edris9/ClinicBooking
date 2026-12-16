using ClinicBooking.SharedKernel;

namespace ClinicBooking.Domain.Journal;

public enum ReferralStatus
{
    Draft,
    Sent,
    Accepted,
    Completed,
    Cancelled
}

/// <summary>A referral sent or being prepared for another care provider.</summary>
public sealed class Referral : ClinicalRecord<Referral>
{
    private Referral(Guid patientId, Guid? visitId, string recipient, string reason, ReferralStatus status,
        DateTimeOffset issuedAt, DateTimeOffset createdAt, string createdBy)
        : base(patientId, visitId, createdAt, createdBy)
    {
        Recipient = recipient;
        Reason = reason;
        Status = status;
        IssuedAt = issuedAt;
    }

    public string Recipient { get; }
    public string Reason { get; }
    public ReferralStatus Status { get; }
    public DateTimeOffset IssuedAt { get; }

    public static Result<Referral> Create(Guid patientId, Guid? visitId, string? recipient, string? reason,
        ReferralStatus status, DateTimeOffset issuedAt, DateTimeOffset createdAt, string? createdBy)
    {
        if (!ValidMetadata(patientId, visitId, createdAt, createdBy) ||
            string.IsNullOrWhiteSpace(recipient) || string.IsNullOrWhiteSpace(reason) ||
            !Enum.IsDefined(status) || issuedAt == default || issuedAt.Offset != TimeSpan.Zero)
        {
            return Result<Referral>.Failure(new Error("Referral.Invalid", "Remissen är ogiltig."));
        }

        return Result<Referral>.Success(new Referral(patientId, visitId, recipient.Trim(), reason.Trim(),
            status, issuedAt, createdAt, createdBy!.Trim()));
    }
}
