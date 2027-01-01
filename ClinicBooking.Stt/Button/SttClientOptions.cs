namespace ClinicBooking.Stt.Button;

public sealed class SttClientOptions(string url, string? apiKey)
{
    public string Url { get; } = url;
    public string? ApiKey { get; } = apiKey;
}
