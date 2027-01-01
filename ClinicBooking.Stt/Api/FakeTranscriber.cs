using Microsoft.Extensions.Options;

namespace ClinicBooking.Stt;

/// <summary>Provides deterministic transcription output for development and tests.</summary>
/// <param name="options">The transcription configuration.</param>
public sealed class FakeTranscriber(IOptions<TranscriptionOptions> options) : ITranscriber
{
    /// <summary>The deterministic text returned by this adapter.</summary>
    public const string TranscribedText = "Det här är en testtranskription.";

    /// <inheritdoc />
    public Task<TranscriptionResult> TranscribeAsync(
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

        return Task.FromResult(result);
    }
}
