using ClinicBooking.Ai.Adapters;
using ClinicBooking.Ai.Ports;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Whisper.net.LibraryLoader;

namespace ClinicBooking.Ai;

/// <summary>Registers AI ports and adapters.</summary>
public static class DependencyInjection
{
    /// <summary>Selects and registers the configured transcription provider.</summary>
    public static IServiceCollection AddAi(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        var section = configuration.GetSection(TranscriptionOptions.SectionName);
        var provider = section[nameof(TranscriptionOptions.Transcriber)]
            ?? TranscriptionProviders.Fake;

        services.AddOptions<TranscriptionOptions>()
            .Bind(section)
            .PostConfigure(options =>
            {
                var modelPath = configuration[TranscriptionOptions.ModelPathConfigurationKey];
                if (!string.IsNullOrWhiteSpace(modelPath))
                {
                    options.ModelPath = modelPath;
                }

                options.UseGpu = configuration.GetValue(
                    TranscriptionOptions.UseGpuConfigurationKey,
                    options.UseGpu);
            });

        switch (provider)
        {
            case TranscriptionProviders.Fake:
                services.AddSingleton<FakeTranscriber>();
                services.AddSingleton<ITranscriber>(serviceProvider =>
                    serviceProvider.GetRequiredService<FakeTranscriber>());
                break;
            case TranscriptionProviders.Whisper:
                RuntimeOptions.RuntimeLibraryOrder =
                [
                    RuntimeLibrary.Cuda12,
                    RuntimeLibrary.Cpu
                ];
                services.AddSingleton<WhisperNetTranscriber>();
                services.AddSingleton<ITranscriber>(serviceProvider =>
                    serviceProvider.GetRequiredService<WhisperNetTranscriber>());
                break;
            default:
                throw new InvalidOperationException(
                    $"Okänd transcriptionsprovider '{provider}'. " +
                    $"Använd '{TranscriptionProviders.Fake}' eller " +
                    $"'{TranscriptionProviders.Whisper}'.");
        }

        services.AddHealthChecks()
            .AddCheck<TranscriberHealthCheck>(TranscriberHealthCheck.Name);

        return services;
    }
}
