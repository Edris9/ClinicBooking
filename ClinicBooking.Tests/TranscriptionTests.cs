using ClinicBooking.Medicine;
using ClinicBooking.Medicine.Ai;
using ClinicBooking.Medicine.Ai.Adapters;
using ClinicBooking.Medicine.Ai.Ports;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Xunit;

public sealed class TranscriptionTests
{
    [Fact]
    public void AddMedicineSelectsFakeProvider()
    {
        using var serviceProvider = BuildServices(TranscriptionProviders.Fake);

        Assert.IsType<FakeTranscriber>(
            serviceProvider.GetRequiredService<ITranscriber>());
    }

    [Fact]
    public void AddMedicineSelectsWhisperNetProvider()
    {
        using var serviceProvider = BuildServices(TranscriptionProviders.WhisperNet);

        Assert.IsType<WhisperNetTranscriber>(
            serviceProvider.GetRequiredService<ITranscriber>());
    }

    [Fact]
    public void AddMedicineRejectsUnknownProvider()
    {
        var services = new ServiceCollection();
        var configuration = BuildConfiguration("Unknown");

        var exception = Assert.Throws<InvalidOperationException>(
            () => services.AddMedicine(configuration));

        Assert.Contains("Unknown", exception.Message);
        Assert.Contains(TranscriptionProviders.Fake, exception.Message);
        Assert.Contains(TranscriptionProviders.WhisperNet, exception.Message);
    }

    [Fact]
    public async Task WhisperNetWithoutModelReturnsFailure()
    {
        var transcriber = new WhisperNetTranscriber(
            Options.Create(new TranscriptionOptions
            {
                Provider = TranscriptionProviders.WhisperNet,
                ModelPath = string.Empty
            }));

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
        services.AddMedicine(BuildConfiguration(provider));
        return services.BuildServiceProvider();
    }

    private static IConfiguration BuildConfiguration(string provider) =>
        new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                [$"{TranscriptionOptions.SectionName}:Provider"] = provider,
                [$"{TranscriptionOptions.SectionName}:ModelPath"] = string.Empty
            })
            .Build();
}
