namespace ClinicBooking.Medicine.Ai;

/// <summary>Defines supported transcription provider names.</summary>
public static class TranscriptionProviders
{
    /// <summary>The deterministic test provider.</summary>
    public const string Fake = "Fake";
    /// <summary>The future managed Whisper.net provider.</summary>
    public const string WhisperNet = "WhisperNet";
}
