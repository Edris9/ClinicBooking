using ClinicBooking.Domain.Journal;
using ClinicBooking.SharedKernel;

namespace ClinicBooking.Application.Journal.Proposals;

public enum ChangeKind
{
    Added,
    Changed,
    Removed,
    Unchanged
}

public enum FieldReviewDecision
{
    Pending,
    Accept,
    Reject
}

public sealed record FieldChange(
    Guid ProposalItemId,
    string TargetEntity,
    Guid? TargetId,
    string FieldName,
    string DisplayName,
    string? OldValue,
    string? NewValue,
    ChangeKind ChangeKind,
    decimal? Confidence,
    string? SourceText)
{
    public FieldReviewDecision Decision { get; set; } = FieldReviewDecision.Pending;
    public bool HasConflict { get; init; }
}

public sealed record ProposalFieldDecision(
    Guid ProposalItemId,
    string FieldName,
    FieldReviewDecision Decision);

public interface IProposalDiffBuilder
{
    Task<Result<IReadOnlyList<FieldChange>>> BuildAsync(
        ChangeProposal proposal, CancellationToken cancellationToken);
    Task<Result> CaptureBaselinesAsync(
        ChangeProposal proposal, CancellationToken cancellationToken);
    Task<IReadOnlyList<FieldChange>> FindConflictsAsync(
        ChangeProposal proposal, CancellationToken cancellationToken);
}

public sealed class ProposalDiffBuilder(IProposalEntityDescriptorRegistry descriptors)
    : IProposalDiffBuilder
{
    public async Task<Result<IReadOnlyList<FieldChange>>> BuildAsync(
        ChangeProposal proposal, CancellationToken cancellationToken)
    {
        var changes = new List<FieldChange>();
        foreach (var item in proposal.Items)
        {
            var descriptor = descriptors.Find(item.TargetEntity);
            if (descriptor is null)
            {
                return Result<IReadOnlyList<FieldChange>>.Failure(
                    new Error("ChangeProposal.Unsupported",
                        $"Entitetstypen {item.TargetEntity} stöds inte."));
            }

            var current = item.TargetId.HasValue
                ? await descriptor.GetFieldsAsync(item.TargetId.Value, cancellationToken)
                : null;
            foreach (var field in descriptor.Fields)
            {
                if (!item.Fields.TryGetValue(field.Name, out var proposed))
                {
                    continue;
                }

                var oldValue = current?.GetValueOrDefault(field.Name);
                var kind = item.Operation == ProposedChangeOperation.Deactivate
                    ? ChangeKind.Removed
                    : oldValue is null && proposed is not null
                        ? ChangeKind.Added
                        : oldValue is not null && proposed is null
                            ? ChangeKind.Removed
                            : string.Equals(oldValue, proposed, StringComparison.Ordinal)
                                ? ChangeKind.Unchanged
                                : ChangeKind.Changed;
                var expected = item.ExpectedOldValues.GetValueOrDefault(field.Name);
                var hasConflict = item.ExpectedOldValues.ContainsKey(field.Name) &&
                    !string.Equals(expected, oldValue, StringComparison.Ordinal);
                changes.Add(new FieldChange(item.Id, descriptor.Key, item.TargetId,
                    field.Name, field.DisplayName, oldValue, proposed, kind,
                    item.Confidence, item.SourceText)
                {
                    Decision = item.AcceptedFields.Contains(field.Name)
                        ? FieldReviewDecision.Accept
                        : item.RejectedFields.Contains(field.Name)
                            ? FieldReviewDecision.Reject
                            : FieldReviewDecision.Pending,
                    HasConflict = hasConflict
                });
            }
        }

        return Result<IReadOnlyList<FieldChange>>.Success(changes);
    }

    public async Task<Result> CaptureBaselinesAsync(
        ChangeProposal proposal, CancellationToken cancellationToken)
    {
        foreach (var item in proposal.Items)
        {
            var descriptor = descriptors.Find(item.TargetEntity);
            if (descriptor is null)
            {
                return Result.Failure(new Error("ChangeProposal.Unsupported",
                    $"Entitetstypen {item.TargetEntity} stöds inte."));
            }

            var values = item.TargetId.HasValue
                ? await descriptor.GetFieldsAsync(item.TargetId.Value, cancellationToken)
                : null;
            var baseline = values is null
                ? new Dictionary<string, string?>()
                : descriptor.Fields.ToDictionary(field => field.Name,
                    field => values.GetValueOrDefault(field.Name));
            var captured = item.CaptureBaseline(baseline);
            if (captured.IsFailure)
            {
                return captured;
            }
        }

        return Result.Success();
    }

    public async Task<IReadOnlyList<FieldChange>> FindConflictsAsync(
        ChangeProposal proposal, CancellationToken cancellationToken)
    {
        var diff = await BuildAsync(proposal, cancellationToken);
        return diff.IsSuccess
            ? diff.Value!.Where(change => change.HasConflict).ToArray()
            : [];
    }
}
