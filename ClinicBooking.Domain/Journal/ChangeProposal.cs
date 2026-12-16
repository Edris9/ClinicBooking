using System.Text.Json;
using ClinicBooking.SharedKernel;

namespace ClinicBooking.Domain.Journal;

public enum ChangeProposalSource
{
    Manual,
    Ai,
    Import
}

public enum ChangeProposalStatus
{
    Draft,
    Accepted,
    Rejected
}

public enum ProposedChangeOperation
{
    Create,
    Update,
    Replace,
    Deactivate
}

public sealed class ChangeProposal : Entity<Guid>
{
    private readonly List<ProposedChange> _items = [];

    private ChangeProposal(Guid id, Guid patientId, ChangeProposalSource source,
        DateTimeOffset createdAt, string createdBy)
    {
        Id = id;
        PatientId = patientId;
        Source = source;
        Status = ChangeProposalStatus.Draft;
        CreatedAt = createdAt;
        CreatedBy = createdBy;
    }

    private ChangeProposal() { }

    public Guid PatientId { get; private set; }
    public ChangeProposalSource Source { get; private set; }
    public ChangeProposalStatus Status { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
    public string CreatedBy { get; private set; } = string.Empty;
    public DateTimeOffset? DecidedAt { get; private set; }
    public string? DecidedBy { get; private set; }
    public bool IsTestData { get; private set; }
    public IReadOnlyList<ProposedChange> Items => _items.AsReadOnly();

    public static Result<ChangeProposal> Create(Guid id, Guid patientId, ChangeProposalSource source,
        DateTimeOffset createdAt, string? createdBy, bool isTestData = false)
    {
        if (id == Guid.Empty || patientId == Guid.Empty || createdAt.Offset != TimeSpan.Zero ||
            createdAt == default || string.IsNullOrWhiteSpace(createdBy) || !Enum.IsDefined(source))
        {
            return Result<ChangeProposal>.Failure(
                new Error("ChangeProposal.Invalid", "Ändringsförslaget är ogiltigt."));
        }

        return Result<ChangeProposal>.Success(new ChangeProposal(
            id, patientId, source, createdAt, createdBy.Trim())
        {
            IsTestData = isTestData
        });
    }

    public Result AddItem(ProposedChange? item)
    {
        if (Status != ChangeProposalStatus.Draft || item is null || item.Id == Guid.Empty ||
            _items.Any(existing => existing.Id == item.Id))
        {
            return Result.Failure(new Error("ChangeProposal.InvalidItem", "Förslagsraden är ogiltig."));
        }

        _items.Add(item);
        return Result.Success();
    }

    public Result Accept(string? userId, DateTimeOffset acceptedAt) =>
        Decide(ChangeProposalStatus.Accepted, userId, acceptedAt);

    public Result Reject(string? userId, DateTimeOffset rejectedAt) =>
        Decide(ChangeProposalStatus.Rejected, userId, rejectedAt);

    private Result Decide(ChangeProposalStatus status, string? userId, DateTimeOffset decidedAt)
    {
        if (Status != ChangeProposalStatus.Draft || _items.Count == 0 ||
            string.IsNullOrWhiteSpace(userId) || decidedAt.Offset != TimeSpan.Zero ||
            decidedAt < CreatedAt)
        {
            return Result.Failure(new Error("ChangeProposal.InvalidDecision", "Beslutet är ogiltigt."));
        }

        Status = status;
        DecidedBy = userId.Trim();
        DecidedAt = decidedAt;
        return Result.Success();
    }
}

public sealed class ProposedChange : Entity<Guid>
{
    private ProposedChange(Guid id, string targetEntity, ProposedChangeOperation operation,
        Guid? targetId, string fieldsJson, decimal? confidence, string? sourceText)
    {
        Id = id;
        TargetEntity = targetEntity;
        Operation = operation;
        TargetId = targetId;
        FieldsJson = fieldsJson;
        Confidence = confidence;
        SourceText = sourceText;
    }

    private ProposedChange() { }

    public string TargetEntity { get; private set; } = string.Empty;
    public ProposedChangeOperation Operation { get; private set; }
    public Guid? TargetId { get; private set; }
    public string FieldsJson { get; private set; } = "{}";
    public decimal? Confidence { get; private set; }
    public string? SourceText { get; private set; }
    public ChangeProposal? Proposal { get; private set; }
    public Guid? ChangeProposalId { get; private set; }
    public IReadOnlyDictionary<string, string?> Fields =>
        JsonSerializer.Deserialize<Dictionary<string, string?>>(FieldsJson)
        ?? new Dictionary<string, string?>();

    public static Result<ProposedChange> Create(Guid id, string? targetEntity,
        ProposedChangeOperation operation, Guid? targetId,
        IReadOnlyDictionary<string, string?>? fields, decimal? confidence, string? sourceText)
    {
        if (id == Guid.Empty || string.IsNullOrWhiteSpace(targetEntity) || !Enum.IsDefined(operation) ||
            fields is null || (operation is ProposedChangeOperation.Update or ProposedChangeOperation.Replace
                or ProposedChangeOperation.Deactivate && !targetId.HasValue) ||
            (confidence.HasValue && confidence.Value is < 0 or > 1))
        {
            return Result<ProposedChange>.Failure(
                new Error("ProposedChange.Invalid", "Förslagsraden är ogiltig."));
        }

        return Result<ProposedChange>.Success(new ProposedChange(
            id, targetEntity.Trim(), operation, targetId,
            JsonSerializer.Serialize(fields), confidence, sourceText));
    }
}

