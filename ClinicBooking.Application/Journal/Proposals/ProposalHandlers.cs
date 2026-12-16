using ClinicBooking.Application.Journal.Common;
using ClinicBooking.Application.Journal.Records;
using ClinicBooking.Domain.Journal;
using ClinicBooking.SharedKernel;
using MediatR;

namespace ClinicBooking.Application.Journal.Proposals;

public sealed class CreateChangeProposalHandler(
    IRepository<ChangeProposal> proposals,
    IJournalUnitOfWork unitOfWork,
    IJournalUserContext user,
    TimeProvider clock,
    IProposalDiffBuilder diffBuilder)
    : IRequestHandler<CreateChangeProposalCommand, Result<ChangeProposal>>
{
    public async Task<Result<ChangeProposal>> Handle(
        CreateChangeProposalCommand request, CancellationToken cancellationToken)
    {
        var created = ChangeProposal.Create(Guid.NewGuid(), request.PatientId, request.Source,
            clock.GetUtcNow(), user.UserId, request.IsTestData);
        if (created.IsFailure)
        {
            return created;
        }

        foreach (var item in request.Items)
        {
            var added = created.Value!.AddItem(item);
            if (added.IsFailure)
            {
                return Result<ChangeProposal>.Failure(added.Error!);
            }
        }

        var baseline = await diffBuilder.CaptureBaselinesAsync(created.Value!, cancellationToken);
        if (baseline.IsFailure)
        {
            return Result<ChangeProposal>.Failure(baseline.Error!);
        }

        await proposals.AddAsync(created.Value!, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return created;
    }

}

public sealed class SubmitChangeProposalHandler(
    IRepository<ChangeProposal> proposals,
    IJournalUnitOfWork unitOfWork,
    IJournalUserContext user,
    TimeProvider clock,
    IProposalDiffBuilder diffBuilder)
    : IRequestHandler<SubmitChangeProposalCommand, Result<ChangeProposal>>
{
    public Task<Result<ChangeProposal>> Handle(
        SubmitChangeProposalCommand request, CancellationToken cancellationToken) =>
        new CreateChangeProposalHandler(
            proposals, unitOfWork, user, clock, diffBuilder).Handle(
            new CreateChangeProposalCommand(
                request.PatientId, request.Source, request.Items, request.IsTestData),
            cancellationToken);
}

public sealed class AcceptChangeProposalHandler(
    IRepository<ChangeProposal> proposals,
    IProposedChangeExecutor executor,
    IJournalUnitOfWork unitOfWork,
    IJournalUserContext user,
    TimeProvider clock,
    IProposalDiffBuilder executorConflicts,
    IProposalEntityDescriptorRegistry descriptors)
    : IRequestHandler<AcceptChangeProposalCommand, Result<ChangeProposal>>
{
    public async Task<Result<ChangeProposal>> Handle(
        AcceptChangeProposalCommand request, CancellationToken cancellationToken)
    {
        var proposal = await proposals.GetByIdAsync(request.ProposalId, cancellationToken);
        if (proposal is null)
        {
            return Result<ChangeProposal>.Failure(JournalErrors.NotFound("Ändringsförslag"));
        }

        var currentDiff = await executorConflicts.BuildAsync(proposal, cancellationToken);
        if (currentDiff.IsFailure)
        {
            return Result<ChangeProposal>.Failure(currentDiff.Error!);
        }
        var conflicts = currentDiff.Value!.Where(change => change.HasConflict).ToArray();
        if (conflicts.Length != 0)
        {
            return Result<ChangeProposal>.Failure(new Error(
                "ChangeProposal.Conflict",
                $"Journalen har ändrats sedan förslaget skapades ({conflicts.Length} konfliktfält)."));
        }

        var decisions = request.Decisions ?? proposal.Items
            .SelectMany(item => item.Fields.Keys.Select(field =>
                new ProposalFieldDecision(item.Id, field, FieldReviewDecision.Accept)))
            .ToArray();
        var decisionLookup = decisions
            .ToLookup(decision => (decision.ProposalItemId, decision.FieldName));

        foreach (var item in proposal.Items.OrderBy(
                     item => item.TargetEntity == JournalEntityNames.Dictation ? 1 : 0))
        {
            var accepted = item.Fields.Keys
                .Where(field => decisionLookup[(item.Id, field)]
                    .Any(decision => decision.Decision == FieldReviewDecision.Accept))
                .ToArray();
            var rejected = item.Fields.Keys
                .Except(accepted, StringComparer.Ordinal)
                .ToArray();
            var recorded = item.RecordDecisions(accepted, rejected);
            if (recorded.IsFailure)
            {
                return Result<ChangeProposal>.Failure(recorded.Error!);
            }

            if (accepted.Length == 0 ||
                !accepted.Any(field => currentDiff.Value!
                    .Any(change => change.ProposalItemId == item.Id &&
                        change.FieldName == field &&
                        change.ChangeKind != ChangeKind.Unchanged)))
            {
                continue;
            }

            var descriptor = descriptors.Find(item.TargetEntity);
            if (descriptor is null)
            {
                return Result<ChangeProposal>.Failure(new Error("ChangeProposal.Unsupported",
                    $"Entitetstypen {item.TargetEntity} stöds inte."));
            }

            var complete = item.TargetId.HasValue
                ? await descriptor.GetFieldsAsync(item.TargetId.Value, cancellationToken)
                    ?? new Dictionary<string, string?>()
                : new Dictionary<string, string?>();
            var approvedFields = new Dictionary<string, string?>(complete, StringComparer.Ordinal);
            foreach (var field in accepted)
            {
                approvedFields[field] = item.Fields[field];
            }

            var execution = await executor.ExecuteAsync(proposal, item, approvedFields, cancellationToken);
            if (execution.IsFailure)
            {
                return Result<ChangeProposal>.Failure(execution.Error!);
            }
        }

        var decision = proposal.Accept(user.UserId, clock.GetUtcNow());
        if (decision.IsFailure)
        {
            return Result<ChangeProposal>.Failure(decision.Error!);
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);
        return Result<ChangeProposal>.Success(proposal);
    }
}

public sealed class RejectChangeProposalHandler(
    IRepository<ChangeProposal> proposals,
    IJournalUnitOfWork unitOfWork,
    IJournalUserContext user,
    TimeProvider clock)
    : IRequestHandler<RejectChangeProposalCommand, Result<ChangeProposal>>
{
    public async Task<Result<ChangeProposal>> Handle(
        RejectChangeProposalCommand request, CancellationToken cancellationToken)
    {
        var proposal = await proposals.GetByIdAsync(request.ProposalId, cancellationToken);
        if (proposal is null)
        {
            return Result<ChangeProposal>.Failure(JournalErrors.NotFound("Ändringsförslag"));
        }

        var decision = proposal.Reject(user.UserId, clock.GetUtcNow());
        if (decision.IsFailure)
        {
            return Result<ChangeProposal>.Failure(decision.Error!);
        }

        foreach (var item in proposal.Items)
        {
            var recorded = item.RecordDecisions([], item.Fields.Keys);
            if (recorded.IsFailure)
            {
                return Result<ChangeProposal>.Failure(recorded.Error!);
            }
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);
        return Result<ChangeProposal>.Success(proposal);
    }
}

