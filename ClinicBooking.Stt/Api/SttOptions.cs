namespace ClinicBooking.Stt;

public sealed class SttOptions
{
    public const string SectionName = "Stt";
    public const string CorsPolicy = "SttBrowser";
    public const int MultipartOverheadBytes = 64 * 1024;
    public const int SampleRate = 16000;
    public const int DefaultMaxFileBytes = 25 * 1024 * 1024;
    public const int DefaultMaxDurationSeconds = 120;
    public const string DefaultListenUrl = "http://127.0.0.1:5050";
    public const string DefaultAllowedOrigin = "http://127.0.0.1:5036";
    public const string SwedishLanguage = TranscriptionOptions.SwedishLanguage;

    public string ListenUrl { get; set; } = DefaultListenUrl;
    public string AllowedOrigin { get; set; } = DefaultAllowedOrigin;
    public string? ApiKey { get; set; }
    public int MaxFileBytes { get; set; } = DefaultMaxFileBytes;
    public int MaxDurationSeconds { get; set; } = DefaultMaxDurationSeconds;
}
