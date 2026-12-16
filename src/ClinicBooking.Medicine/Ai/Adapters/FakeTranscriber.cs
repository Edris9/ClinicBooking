using ClinicBooking.Medicine.Ai.Ports;
using ClinicBooking.SharedKernel;
using Microsoft.Extensions.Options;

namespace ClinicBooking.Medicine.Ai.Adapters;

/// <summary>Provides deterministic transcription output for development and tests.</summary>
/// <param name="options">The transcription configuration.</param>
public sealed class FakeTranscriber(IOptions<TranscriptionOptions> options) : ITranscriber
{
    /// <summary>The deterministic text returned by this adapter.</summary>
    public const string TranscribedText = "Patienten mår bättre.";

    /// <inheritdoc />
    public Task<Result<TranscriptionResult>> TranscribeAsync(
        Stream audio,
        string language,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(audio);
        cancellationToken.ThrowIfCancellationRequested();

        var result = new TranscriptionResult(
            TranscribedText,
            string.IsNullOrWhiteSpace(language) ? options.Value.Language : language,
            TranscriptionProviders.Fake,
            "1",
            TimeSpan.Zero);

        return Task.FromResult(Result<TranscriptionResult>.Success(result));
    }
}
