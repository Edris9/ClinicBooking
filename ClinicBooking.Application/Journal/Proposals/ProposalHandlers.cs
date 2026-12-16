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
    TimeProvider clock)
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

        await proposals.AddAsync(created.Value!, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return created;
    }
}

public sealed class AcceptChangeProposalHandler(
    IRepository<ChangeProposal> proposals,
    IProposedChangeExecutor executor,
    IJournalUnitOfWork unitOfWork,
    IJournalUserContext user,
    TimeProvider clock)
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

        foreach (var item in proposal.Items.OrderBy(
                     item => item.TargetEntity == JournalEntityNames.Dictation ? 1 : 0))
        {
            var execution = await executor.ExecuteAsync(proposal, item, cancellationToken);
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

        await unitOfWork.SaveChangesAsync(cancellationToken);
        return Result<ChangeProposal>.Success(proposal);
    }
}

