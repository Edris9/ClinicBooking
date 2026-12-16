using ClinicBooking.SharedKernel;

namespace ClinicBooking.Medicine.Ai.Ports;

/// <summary>Defines speech-to-text without coupling consumers to an adapter.</summary>
public interface ITranscriber
{
    /// <summary>Transcribes an audio stream without taking ownership of it.</summary>
    Task<Result<TranscriptionResult>> TranscribeAsync(
        Stream audio,
        string language,
        CancellationToken cancellationToken = default);
}
