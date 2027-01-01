namespace ClinicBooking.Stt;

/// <summary>Configures the selected transcriber and its runtime.</summary>
public sealed class TranscriptionOptions
{
    /// <summary>The configuration section name.</summary>
    public const string SectionName = "Stt";
    /// <summary>The Whisper configuration section name.</summary>
    public const string WhisperSectionName = "Whisper";
    /// <summary>The configured local Whisper model path key.</summary>
    public const string ModelPathConfigurationKey =
        SectionName + ":" + WhisperSectionName + ":ModelPath";
    /// <summary>The configured Whisper GPU request key.</summary>
    public const string UseGpuConfigurationKey =
        SectionName + ":" + WhisperSectionName + ":UseGpu";
    /// <summary>The default transcription language.</summary>
    public const string SwedishLanguage = "sv";

    /// <summary>Gets or sets the configured transcriber name.</summary>
    public string Transcriber { get; set; } = TranscriptionProviders.Fake;
    /// <summary>Gets or sets the local GGML model file.</summary>
    public string ModelPath { get; set; } = string.Empty;
    /// <summary>Gets or sets the default transcription language.</summary>
    public string Language { get; set; } = SwedishLanguage;
    /// <summary>Gets or sets whether GPU execution should be requested.</summary>
    public bool UseGpu { get; set; }
}
