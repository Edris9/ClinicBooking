using ClinicBooking.Ai;
using ClinicBooking.Stt;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

public sealed class WhisperNetIntegrationTests
{
    [WhisperNetIntegrationFact]
    public async Task TranscribesConfiguredSwedishAudio()
    {
        var audioPath = Environment.GetEnvironmentVariable("WHISPER_TEST_AUDIO")!;
        var configuration = new ConfigurationBuilder()
            .AddEnvironmentVariables()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Ai:Transcriber"] = TranscriptionProviders.Whisper,
                ["Ai:Language"] = "sv",
                ["Ai:Whisper:UseGpu"] = "true"
            })
            .Build();
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddStt(configuration);
        using var serviceProvider = services.BuildServiceProvider();

        await using var wavAudio = File.OpenRead(audioPath);
        var audioFile = new FormFile(
            wavAudio,
            0,
            wavAudio.Length,
            "audio",
            Path.GetFileName(audioPath));
        var result = await serviceProvider
            .GetRequiredService<IAudioTranscriptionService>()
            .TranscribeAsync(audioFile, CancellationToken.None);

        Assert.False(string.IsNullOrWhiteSpace(result.Text));
        Assert.Contains(
            result.Runtime,
            new[] { TranscriptionRuntimeNames.Cuda12, TranscriptionRuntimeNames.Cpu });
    }
}

public sealed class WhisperNetIntegrationFactAttribute : FactAttribute
{
    public WhisperNetIntegrationFactAttribute()
    {
        var audioPath = Environment.GetEnvironmentVariable("WHISPER_TEST_AUDIO");
        var modelPath = Environment.GetEnvironmentVariable("AI__WHISPER__MODELPATH");
        if (!OperatingSystem.IsWindows())
        {
            Skip = "Whisper integration test currently requires Windows audio decoding.";
        }
        else if (string.IsNullOrWhiteSpace(audioPath) ||
                 !File.Exists(audioPath) ||
                 !Path.GetExtension(audioPath).Equals(".wav", StringComparison.OrdinalIgnoreCase))
        {
            Skip = "Set WHISPER_TEST_AUDIO to an existing WAV audio file.";
        }
        else if (string.IsNullOrWhiteSpace(modelPath) || !File.Exists(modelPath))
        {
            Skip = "Set AI__WHISPER__MODELPATH to an existing local Whisper model.";
        }
    }
}
