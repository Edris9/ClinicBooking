using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Whisper.net.LibraryLoader;

namespace ClinicBooking.Stt;

/// <summary>Registers the configured speech-to-text implementation.</summary>
public static class TranscriberRegistration
{
    /// <summary>Selects and registers Fake or Whisper.net.</summary>
    public static IServiceCollection AddSttTranscriber(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        var section = configuration.GetSection(TranscriptionOptions.SectionName);
        var configurationOptions = section.Get<TranscriptionOptions>()
            ?? new TranscriptionOptions();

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

        services.AddOptions<TranscriptionOptions>()
            .Validate(
                options => options.Transcriber is TranscriptionProviders.Fake or
                TranscriptionProviders.Whisper,
                $"Transcriber must be '{TranscriptionProviders.Fake}' or " +
                $"'{TranscriptionProviders.Whisper}'.")
            .ValidateOnStart();

        switch (configurationOptions.Transcriber)
        {
            case TranscriptionProviders.Fake:
                services.AddSingleton<ITranscriber, FakeTranscriber>();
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
                    $"Unknown transcription provider '{configurationOptions.Transcriber}'. " +
                    $"Use '{TranscriptionProviders.Fake}' or " +
                    $"'{TranscriptionProviders.Whisper}'.");
        }

        services.AddHealthChecks()
            .AddCheck<TranscriberHealthCheck>(TranscriberHealthCheck.Name);

        return services;
    }
}
