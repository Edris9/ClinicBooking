namespace ClinicBooking.Medicine.Ai;

/// <summary>Configures the selected transcriber and its future runtime.</summary>
public sealed class TranscriptionOptions
{
    /// <summary>The configuration section name.</summary>
    public const string SectionName = "Transcription";

    /// <summary>Gets or sets the provider name.</summary>
    public string Provider { get; set; } = TranscriptionProviders.Fake;
    /// <summary>Gets or sets the local model file or directory.</summary>
    public string ModelPath { get; set; } = string.Empty;
    /// <summary>Gets or sets the default transcription language.</summary>
    public string Language { get; set; } = "sv";
    /// <summary>Gets or sets whether GPU execution should be requested later.</summary>
    public bool UseGpu { get; set; }
    /// <summary>Gets or sets the configured audio retention policy.</summary>
    public string AudioRetention { get; set; } = "DeleteAfter";
}
