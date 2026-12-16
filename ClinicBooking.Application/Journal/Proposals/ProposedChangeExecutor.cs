using ClinicBooking.Domain.Journal;
using ClinicBooking.SharedKernel;

namespace ClinicBooking.Application.Journal.Proposals;

public sealed class ProposedChangeExecutor(
    IProposalEntityDescriptorRegistry descriptors,
    IPlaceholderResolver placeholders)
    : IProposedChangeExecutor
{
    public async Task<Result> ExecuteAsync(
        ChangeProposal proposal, ProposedChange change,
        IReadOnlyDictionary<string, string?> approvedFields,
        CancellationToken cancellationToken)
    {
        var descriptor = descriptors.Find(change.TargetEntity);
        if (descriptor is null)
        {
            return Result.Failure(new Error("ChangeProposal.Unsupported",
                $"Entitetstypen {change.TargetEntity} stöds inte."));
        }

        var values = new Dictionary<string, string?>(approvedFields, StringComparer.Ordinal);
        if (change.TargetEntity == JournalEntityNames.Dictation &&
            values.TryGetValue(ProposalFieldNames.EditedText, out var editedText) &&
            editedText is not null)
        {
            values[ProposalFieldNames.EditedText] = await placeholders.ResolveAsync(
                proposal.PatientId, editedText, cancellationToken);
        }

        try
        {
            return await descriptor.WriteAsync(proposal, change, values, cancellationToken);
        }
        catch (Exception exception) when (exception is InvalidDataException or FormatException
                                          or KeyNotFoundException or ArgumentException)
        {
            return Result.Failure(new Error("ChangeProposal.InvalidFields",
                "Förslagsradens fält är ogiltiga."));
        }
    }
}
