using ClinicBooking.Ai;
using ClinicBooking.Ai.Adapters;
using ClinicBooking.Ai.Ports;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Whisper.net.LibraryLoader;
using Xunit;

public sealed class TranscriptionTests
{
    [Fact]
    public void AddAiSelectsFakeProvider()
    {
        using var serviceProvider = BuildServices(TranscriptionProviders.Fake);

        Assert.IsType<FakeTranscriber>(
            serviceProvider.GetRequiredService<ITranscriber>());
    }

    [Fact]
    public void AddAiSelectsWhisperNetProvider()
    {
        using var serviceProvider = BuildServices(TranscriptionProviders.Whisper);

        Assert.IsType<WhisperNetTranscriber>(
            serviceProvider.GetRequiredService<ITranscriber>());
        Assert.Equal(
            new[] { RuntimeLibrary.Cuda12, RuntimeLibrary.Cpu },
            RuntimeOptions.RuntimeLibraryOrder);
    }

    [Fact]
    public void AddAiReadsModelPathFromAiWhisperConfiguration()
    {
        var services = new ServiceCollection();
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                [$"{TranscriptionOptions.SectionName}:Transcriber"] =
                    TranscriptionProviders.Whisper,
                ["Ai:Whisper:ModelPath"] = "configured-model.bin"
            })
            .Build();

        services.AddAi(configuration);
        using var serviceProvider = services.BuildServiceProvider();

        Assert.Equal(
            "configured-model.bin",
            serviceProvider.GetRequiredService<IOptions<TranscriptionOptions>>()
                .Value.ModelPath);
    }

    [Fact]
    public void AddAiRejectsUnknownProvider()
    {
        var services = new ServiceCollection();
        var configuration = BuildConfiguration("Unknown");

        var exception = Assert.Throws<InvalidOperationException>(
            () => services.AddAi(configuration));

        Assert.Contains("Unknown", exception.Message);
        Assert.Contains(TranscriptionProviders.Fake, exception.Message);
        Assert.Contains(TranscriptionProviders.Whisper, exception.Message);
    }

    [Fact]
    public async Task WhisperNetWithoutModelReturnsFailure()
    {
        var transcriber = new WhisperNetTranscriber(
            Options.Create(new TranscriptionOptions
            {
                Transcriber = TranscriptionProviders.Whisper,
                ModelPath = string.Empty
            }),
            NullLogger<WhisperNetTranscriber>.Instance);

        var result = await transcriber.TranscribeAsync(
            new MemoryStream(),
            "sv");

        Assert.True(result.IsFailure);
        Assert.Equal("Modell ej konfigurerad", result.Error?.Message);
    }

    [Fact]
    public async Task FakeTranscriberReturnsExpectedText()
    {
        var transcriber = new FakeTranscriber(
            Options.Create(new TranscriptionOptions()));

        var result = await transcriber.TranscribeAsync(
            new MemoryStream(),
            "sv");

        Assert.True(result.IsSuccess);
        Assert.NotNull(result.Value);
        Assert.Equal(FakeTranscriber.TranscribedText, result.Value.Text);
        Assert.Equal("sv", result.Value.Language);
    }

    private static ServiceProvider BuildServices(string provider)
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddAi(BuildConfiguration(provider));
        return services.BuildServiceProvider();
    }

    private static IConfiguration BuildConfiguration(string provider) =>
        new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                [$"{TranscriptionOptions.SectionName}:Transcriber"] = provider,
                [$"{TranscriptionOptions.SectionName}:ModelPath"] = string.Empty
            })
            .Build();
}
