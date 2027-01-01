namespace ClinicBooking.Stt;

/// <summary>Defines supported transcription provider names.</summary>
public static class TranscriptionProviders
{
    /// <summary>The deterministic test provider.</summary>
    public const string Fake = "Fake";
    /// <summary>The local Whisper.net provider.</summary>
    public const string Whisper = "Whisper";
}
