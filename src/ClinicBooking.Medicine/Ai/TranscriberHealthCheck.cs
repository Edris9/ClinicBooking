using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Options;

namespace ClinicBooking.Medicine.Ai;

/// <summary>Reports transcriber selection and model path availability.</summary>
/// <param name="options">The transcription configuration.</param>
public sealed class TranscriberHealthCheck(
    IOptions<TranscriptionOptions> options) : IHealthCheck
{
    /// <summary>The registered health check name.</summary>
    public const string Name = "transcriber";

    /// <inheritdoc />
    public Task<HealthCheckResult> CheckHealthAsync(
        HealthCheckContext context,
        CancellationToken cancellationToken = default)
    {
        var configuration = options.Value;
        var modelExists = TranscriptionModelPath.Exists(configuration.ModelPath);
        var data = new Dictionary<string, object>
        {
            ["provider"] = configuration.Provider,
            ["modelExists"] = modelExists
        };

        var result = configuration.Provider == TranscriptionProviders.WhisperNet && !modelExists
            ? HealthCheckResult.Degraded("Whisper.net-modellen saknas.", data: data)
            : HealthCheckResult.Healthy("Transcribern är konfigurerad.", data);

        return Task.FromResult(result);
    }
}
