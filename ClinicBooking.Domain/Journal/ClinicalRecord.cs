using ClinicBooking.SharedKernel;

namespace ClinicBooking.Domain.Journal;

/// <summary>Metadata shared by versioned clinical records.</summary>
public abstract class ClinicalRecord : Entity<Guid>
{
    protected ClinicalRecord(Guid patientId, Guid? visitId, DateTimeOffset createdAt, string createdBy)
    {
        Id = Guid.NewGuid();
        PatientId = patientId;
        VisitId = visitId;
        CreatedAt = createdAt;
        CreatedBy = createdBy;
    }

    public Guid PatientId { get; }
    public Guid? VisitId { get; }
    public DateTimeOffset CreatedAt { get; }
    public string CreatedBy { get; }
    public DateTimeOffset? ModifiedAt { get; private set; }
    public string? ModifiedBy { get; private set; }
    public Guid? ReplacedById { get; private set; }
    public bool IsDeleted { get; private set; }

    /// <summary>Marks a record as deleted without removing its historical data.</summary>
    public Result SoftDelete(string? userId, DateTimeOffset deletedAt)
    {
        if (IsDeleted)
        {
            return Result.Failure(new Error("ClinicalRecord.Deleted", "Posten är redan borttagen."));
        }

        if (string.IsNullOrWhiteSpace(userId) || deletedAt.Offset != TimeSpan.Zero ||
            deletedAt < (ModifiedAt ?? CreatedAt))
        {
            return Result.Failure(new Error("ClinicalRecord.InvalidDeletion", "Borttagningen är ogiltig."));
        }

        IsDeleted = true;
        ModifiedAt = deletedAt;
        ModifiedBy = userId.Trim();
        return Result.Success();
    }

    protected static bool ValidMetadata(Guid patientId, Guid? visitId, DateTimeOffset createdAt, string? createdBy) =>
        patientId != Guid.Empty && visitId != Guid.Empty &&
        createdAt != default && createdAt.Offset == TimeSpan.Zero &&
        !string.IsNullOrWhiteSpace(createdBy);

    protected Result MarkReplacedBy(ClinicalRecord replacement)
    {
        if (IsDeleted || ReplacedById.HasValue)
        {
            return Result.Failure(new Error("ClinicalRecord.Inactive", "Posten är redan ersatt eller borttagen."));
        }

        if (replacement.GetType() != GetType() || replacement.PatientId != PatientId ||
            replacement.Id == Id || replacement.CreatedAt < CreatedAt ||
            replacement.IsDeleted || replacement.ReplacedById.HasValue)
        {
            return Result.Failure(new Error("ClinicalRecord.InvalidReplacement", "Ersättningsposten är ogiltig."));
        }

        ReplacedById = replacement.Id;
        ModifiedAt = replacement.CreatedAt;
        ModifiedBy = replacement.CreatedBy;
        return Result.Success();
    }
}
