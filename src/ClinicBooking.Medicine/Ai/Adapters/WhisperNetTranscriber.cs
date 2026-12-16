using ClinicBooking.Medicine.Ai.Ports;
using ClinicBooking.SharedKernel;
using Microsoft.Extensions.Options;

namespace ClinicBooking.Medicine.Ai.Adapters;

/// <summary>Represents the future Whisper.net adapter without loading a model.</summary>
/// <param name="options">The transcription configuration.</param>
public sealed class WhisperNetTranscriber(
    IOptions<TranscriptionOptions> options) : ITranscriber
{
    /// <inheritdoc />
    public Task<Result<TranscriptionResult>> TranscribeAsync(
        Stream audio,
        string language,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(audio);
        cancellationToken.ThrowIfCancellationRequested();

        if (!TranscriptionModelPath.Exists(options.Value.ModelPath))
        {
            return Task.FromResult(Result<TranscriptionResult>.Failure(
                new Error("Transcription.ModelNotConfigured", "Modell ej konfigurerad")));
        }

        return Task.FromResult(Result<TranscriptionResult>.Failure(
            new Error(
                "Transcription.WhisperNetNotImplemented",
                "Whisper.net-anrop är inte implementerat ännu")));
    }
}
