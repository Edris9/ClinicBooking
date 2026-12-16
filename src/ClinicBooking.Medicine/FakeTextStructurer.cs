using ClinicBooking.Application.Journal.Proposals;
using ClinicBooking.Domain.Journal;

namespace ClinicBooking.Medicine;

/// <summary>Returns a deterministic draft proposal without invoking an AI model.</summary>
public sealed class FakeTextStructurer : ITextStructurer
{
    /// <inheritdoc />
    public Task<ChangeProposal> ProposeAsync(
        Guid patientId, string sourceText, CancellationToken cancellationToken)
    {
        var proposal = ChangeProposal.Create(Guid.NewGuid(), patientId, ChangeProposalSource.Ai,
            DateTimeOffset.UtcNow, "fake-text-structurer", true).Value!;
        var item = ProposedChange.Create(
            Guid.NewGuid(), JournalEntityNames.Dictation, ProposedChangeOperation.Create, null,
            new Dictionary<string, string?>
            {
                [ProposalFieldNames.RawText] = sourceText,
                [ProposalFieldNames.EditedText] = "Förslag: " + sourceText,
                [ProposalFieldNames.Language] = "sv",
                [ProposalFieldNames.Model] = "fake-text-structurer",
                [ProposalFieldNames.ModelVersion] = "1"
            }, 1m, sourceText).Value!;
        proposal.AddItem(item);
        return Task.FromResult(proposal);
    }
}

