using ClinicBooking.Stt;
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
    public void AddSttSelectsFakeProvider()
    {
        using var serviceProvider = BuildServices(TranscriptionProviders.Fake);

        Assert.IsType<FakeTranscriber>(
            serviceProvider.GetRequiredService<ITranscriber>());
    }

    [Fact]
    public void AddSttSelectsWhisperNetProvider()
    {
        using var serviceProvider = BuildServices(TranscriptionProviders.Whisper);

        Assert.IsType<WhisperNetTranscriber>(
            serviceProvider.GetRequiredService<ITranscriber>());
        Assert.Equal(
            new[] { RuntimeLibrary.Cuda12, RuntimeLibrary.Cpu },
            RuntimeOptions.RuntimeLibraryOrder);
    }

    [Fact]
    public void AddSttReadsModelPathFromSttWhisperConfiguration()
    {
        var services = new ServiceCollection();
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                [$"{TranscriptionOptions.SectionName}:Transcriber"] =
                    TranscriptionProviders.Whisper,
                ["Stt:Whisper:ModelPath"] = "configured-model.bin"
            })
            .Build();

        services.AddStt(configuration);
        using var serviceProvider = services.BuildServiceProvider();

        Assert.Equal(
            "configured-model.bin",
            serviceProvider.GetRequiredService<IOptions<TranscriptionOptions>>()
                .Value.ModelPath);
    }

    [Fact]
    public void AddSttRejectsUnknownProvider()
    {
        var services = new ServiceCollection();
        var configuration = BuildConfiguration("Unknown");

        var exception = Assert.Throws<InvalidOperationException>(
            () => services.AddStt(configuration));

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

        await Assert.ThrowsAsync<ModelUnavailableException>(
            () => transcriber.TranscribeAsync(new MemoryStream(), "sv"));
    }

    [Fact]
    public async Task FakeTranscriberReturnsExpectedText()
    {
        var transcriber = new FakeTranscriber(
            Options.Create(new TranscriptionOptions()));

        var result = await transcriber.TranscribeAsync(
            new MemoryStream(),
            "sv");

        Assert.Equal(FakeTranscriber.TranscribedText, result.Text);
        Assert.Equal("sv", result.Language);
    }

    private static ServiceProvider BuildServices(string provider)
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddStt(BuildConfiguration(provider));
        return services.BuildServiceProvider();
    }

    private static IConfiguration BuildConfiguration(string provider) =>
        new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                [$"{TranscriptionOptions.SectionName}:Transcriber"] = provider,
                [TranscriptionOptions.ModelPathConfigurationKey] = string.Empty
            })
            .Build();
}
