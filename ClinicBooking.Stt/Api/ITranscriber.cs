namespace ClinicBooking.Stt;

/// <summary>Defines speech-to-text without coupling consumers to an adapter.</summary>
public interface ITranscriber
{
    /// <summary>
    /// Transcribes a 16 kHz mono WAV stream without taking ownership of it.
    /// </summary>
    Task<TranscriptionResult> TranscribeAsync(
        Stream audio,
        string language,
        CancellationToken cancellationToken = default);
}
