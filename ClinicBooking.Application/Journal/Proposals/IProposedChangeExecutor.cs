using ClinicBooking.Domain.Journal;
using ClinicBooking.SharedKernel;

namespace ClinicBooking.Application.Journal.Proposals;

public interface IProposedChangeExecutor
{
    Task<Result> ExecuteAsync(
        ChangeProposal proposal, ProposedChange change,
        IReadOnlyDictionary<string, string?> approvedFields,
        CancellationToken cancellationToken);
}

public interface IPlaceholderResolver
{
    Task<string> ResolveAsync(Guid patientId, string text, CancellationToken cancellationToken);
}

public interface ITextStructurer
{
    Task<ChangeProposal> ProposeAsync(Guid patientId, string sourceText,
        CancellationToken cancellationToken);
}

