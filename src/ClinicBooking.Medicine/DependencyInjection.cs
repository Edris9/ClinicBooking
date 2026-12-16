using ClinicBooking.Medicine.Ai;
using ClinicBooking.Medicine.Ai.Adapters;
using ClinicBooking.Medicine.Ai.Ports;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace ClinicBooking.Medicine;

/// <summary>Registers Medicine ports and adapters.</summary>
public static class DependencyInjection
{
    /// <summary>Selects and registers the configured transcription provider.</summary>
    public static IServiceCollection AddMedicine(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        var section = configuration.GetSection(TranscriptionOptions.SectionName);
        var provider = section[nameof(TranscriptionOptions.Provider)]
            ?? TranscriptionProviders.Fake;

        services.AddOptions<TranscriptionOptions>().Bind(section);

        switch (provider)
        {
            case TranscriptionProviders.Fake:
                services.AddSingleton<FakeTranscriber>();
                services.AddSingleton<ITranscriber>(serviceProvider =>
                    serviceProvider.GetRequiredService<FakeTranscriber>());
                break;
            case TranscriptionProviders.WhisperNet:
                services.AddSingleton<WhisperNetTranscriber>();
                services.AddSingleton<ITranscriber>(serviceProvider =>
                    serviceProvider.GetRequiredService<WhisperNetTranscriber>());
                break;
            default:
                throw new InvalidOperationException(
                    $"Okänd transcriptionsprovider '{provider}'. " +
                    $"Använd '{TranscriptionProviders.Fake}' eller " +
                    $"'{TranscriptionProviders.WhisperNet}'.");
        }

        services.AddHealthChecks()
            .AddCheck<TranscriberHealthCheck>(TranscriberHealthCheck.Name);

        return services;
    }
}
