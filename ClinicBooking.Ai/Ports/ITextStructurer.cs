using ClinicBooking.Domain.Journal;

namespace ClinicBooking.Ai.Ports;

/// <summary>Defines optional medical text structuring.</summary>
public interface ITextStructurer
{
    /// <summary>Creates a reviewable proposal from source text.</summary>
    Task<ChangeProposal> ProposeAsync(
        Guid patientId,
        string sourceText,
        CancellationToken cancellationToken);
}
