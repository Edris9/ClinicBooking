using ClinicBooking.SharedKernel;

namespace ClinicBooking.Domain.Journal;

/// <summary>Metadata shared by versioned clinical records.</summary>
public abstract class ClinicalRecord : Entity<Guid>
{
    private byte[] _rowVersion = [];

    protected ClinicalRecord(Guid patientId, Guid? visitId, DateTimeOffset createdAt, string createdBy)
        : this(Guid.NewGuid(), patientId, visitId, createdAt, createdBy)
    {
    }

    protected ClinicalRecord(Guid id, Guid patientId, Guid? visitId, DateTimeOffset createdAt, string createdBy)
    {
        Id = id;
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
    /// <summary>Database-generated concurrency token; returned as a defensive copy.</summary>
    public byte[] RowVersion => (byte[])_rowVersion.Clone();

    /// <summary>Marks a record as deleted without removing its historical data.</summary>
    public virtual Result SoftDelete(string? userId, DateTimeOffset deletedAt)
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

    protected Result RecordModification(string? userId, DateTimeOffset changedAt)
    {
        if (IsDeleted || ReplacedById.HasValue)
        {
            return Result.Failure(new Error("ClinicalRecord.Inactive", "Posten är redan ersatt eller borttagen."));
        }

        if (string.IsNullOrWhiteSpace(userId) || changedAt.Offset != TimeSpan.Zero ||
            changedAt < (ModifiedAt ?? CreatedAt))
        {
            return Result.Failure(new Error("ClinicalRecord.InvalidChange", "Ändringen är ogiltig."));
        }

        ModifiedAt = changedAt;
        ModifiedBy = userId.Trim();
        return Result.Success();
    }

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

    /// <summary>Links a source record to a replacement without changing either clinical payload.</summary>
    public Result ReplaceWith(ClinicalRecord replacement) => MarkReplacedBy(replacement);
}

/// <summary>Provides type-safe replacement for a clinical record.</summary>
public abstract class ClinicalRecord<TRecord> : ClinicalRecord where TRecord : ClinicalRecord<TRecord>
{
    protected ClinicalRecord(Guid patientId, Guid? visitId, DateTimeOffset createdAt, string createdBy)
        : base(patientId, visitId, createdAt, createdBy)
    {
    }

    protected ClinicalRecord(Guid id, Guid patientId, Guid? visitId, DateTimeOffset createdAt, string createdBy)
        : base(id, patientId, visitId, createdAt, createdBy)
    {
    }

    /// <summary>Links a new version while retaining the original clinical content.</summary>
    public Result ReplaceWith(TRecord? replacement) =>
        replacement is null
            ? Result.Failure(new Error("ClinicalRecord.InvalidReplacement", "Ersättningspost saknas."))
            : MarkReplacedBy(replacement);
}
