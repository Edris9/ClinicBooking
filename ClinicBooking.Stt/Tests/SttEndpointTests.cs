using System.Net;
using System.Net.Http.Json;
using System.Net.Http.Headers;
using System.Text.Json;
using ClinicBooking.Stt;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using NAudio.Wave;
using Xunit;

public sealed class SttEndpointTests
{
    [Fact]
    public async Task TranscribeReturnsFakeTextAndAudioDuration()
    {
        await using var host = await StartHostAsync();

        using var response = await PostAudioAsync(host.Client, CreateWav());
        var result = await response.Content.ReadFromJsonAsync<TranscriptionResponse>();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(FakeTranscriber.TranscribedText, result?.Text);
        Assert.Equal(1000, result?.DurationMs);
        Assert.Equal(TranscriptionRuntimeNames.Fake, result?.Runtime);
    }

    [Fact]
    public async Task TranscribeConvertsStereoAudioToSixteenKilohertzMonoPcm()
    {
        var transcriber = new AudioShapeTranscriber();
        await using var host = await StartHostAsync(transcriber: transcriber);

        using var response = await PostAudioAsync(
            host.Client,
            CreateWav(sampleRate: 44100, channels: 2));
        var result = await response.Content.ReadFromJsonAsync<TranscriptionResponse>();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("sv", transcriber.Language);
        Assert.Equal(16000, transcriber.WaveFormat?.SampleRate);
        Assert.Equal(1, transcriber.WaveFormat?.Channels);
        Assert.Equal(16, transcriber.WaveFormat?.BitsPerSample);
        Assert.Equal(1000, result?.DurationMs);
    }

    [Fact]
    public async Task InvalidAudioReturnsBadRequestProblemDetails()
    {
        await using var host = await StartHostAsync();

        using var response = await PostAudioAsync(host.Client, [1, 2, 3]);
        var problem = await response.Content.ReadFromJsonAsync<JsonElement>();

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("Ogiltigt ljudformat.", problem.GetProperty("title").GetString());
    }

    [Fact]
    public async Task OversizedAudioReturnsPayloadTooLarge()
    {
        await using var host = await StartHostAsync(maxFileBytes: 128);

        using var response = await PostAudioAsync(host.Client, CreateWav());

        Assert.Equal(HttpStatusCode.RequestEntityTooLarge, response.StatusCode);
    }

    [Fact]
    public async Task AudioOverConfiguredDurationReturnsPayloadTooLarge()
    {
        await using var host = await StartHostAsync(maxDurationSeconds: 1);

        using var response = await PostAudioAsync(host.Client, CreateWav(seconds: 2));

        Assert.Equal(HttpStatusCode.RequestEntityTooLarge, response.StatusCode);
    }

    [Fact]
    public async Task ConfiguredApiKeyIsRequiredForTranscription()
    {
        await using var host = await StartHostAsync(apiKey: "test-key");

        using var response = await PostAudioAsync(host.Client, CreateWav());
        var problem = await response.Content.ReadFromJsonAsync<JsonElement>();

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Equal(
            "API-nyckel saknas eller är ogiltig.",
            problem.GetProperty("title").GetString());
    }

    [Fact]
    public async Task OpenApiDocumentDescribesVersionedTranscriptionEndpoint()
    {
        await using var host = await StartHostAsync();

        var document = await host.Client.GetFromJsonAsync<JsonElement>(
            SttOpenApi.DocumentPath);

        Assert.Equal("3.0.1", document.GetProperty("openapi").GetString());
        Assert.True(document.GetProperty("paths").TryGetProperty(
            SttRoutes.Transcribe,
            out _));
    }

    [Fact]
    public async Task HealthReportsFakeWithoutLoadingAModel()
    {
        await using var host = await StartHostAsync();

        var health = await host.Client.GetFromJsonAsync<TranscriptionHealthResponse>(
            SttRoutes.Health);

        Assert.NotNull(health);
        Assert.Equal("Fake", health.Provider);
        Assert.Equal("NotRequired", health.ModelStatus);
        Assert.Equal(TranscriptionRuntimeNames.Fake, health.Runtime);
    }

    [Fact]
    public async Task HealthReportsMissingWhisperModelWithoutLoadingIt()
    {
        await using var host = await StartHostAsync(
            provider: TranscriptionProviders.Whisper,
            modelPath: Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid():N}.bin"));

        var health = await host.Client.GetFromJsonAsync<TranscriptionHealthResponse>(
            SttRoutes.Health);

        Assert.NotNull(health);
        Assert.Equal("Whisper", health.Provider);
        Assert.Equal("Missing", health.ModelStatus);
        Assert.Equal(TranscriptionRuntimeNames.NotLoaded, health.Runtime);
    }

    private static async Task<TestHost> StartHostAsync(
        int maxFileBytes = 1024 * 1024,
        int maxDurationSeconds = 120,
        string provider = TranscriptionProviders.Fake,
        string? modelPath = null,
        string? apiKey = null,
        ITranscriber? transcriber = null)
    {
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseTestServer();
        builder.Configuration.AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Stt:Transcriber"] = provider,
            [TranscriptionOptions.ModelPathConfigurationKey] = modelPath,
            ["Stt:MaxFileBytes"] = maxFileBytes.ToString(),
            ["Stt:MaxDurationSeconds"] = maxDurationSeconds.ToString(),
            ["Stt:ApiKey"] = apiKey,
            ["Stt:AllowedOrigin"] = "http://127.0.0.1:5036"
        });
        builder.Services.AddStt(builder.Configuration);
        if (transcriber is not null)
        {
            builder.Services.AddSingleton(transcriber);
        }

        var app = builder.Build();
        app.UseExceptionHandler();
        app.UseStatusCodePages();
        app.UseCors(SttOptions.CorsPolicy);
        app.UseSttApiKey(apiKey);
        app.MapTranscriptionEndpoints();
        app.MapSttOpenApi();
        await app.StartAsync();

        return new TestHost(app, app.GetTestClient());
    }

    private static async Task<HttpResponseMessage> PostAudioAsync(
        HttpClient client,
        byte[] bytes)
    {
        using var form = new MultipartFormDataContent();
        using var audio = new ByteArrayContent(bytes);
        audio.Headers.ContentType = new MediaTypeHeaderValue("audio/wav");
        form.Add(audio, "audio", "recording.wav");
        return await client.PostAsync(SttRoutes.Transcribe, form);
    }

    private static byte[] CreateWav(
        int sampleRate = 16000,
        short channels = 1,
        int seconds = 1)
    {
        const short bitsPerSample = 16;
        var sampleCount = sampleRate * seconds;
        var dataLength = sampleCount * channels * bitsPerSample / 8;
        var wav = new byte[44 + dataLength];
        using var stream = new MemoryStream(wav);
        using var writer = new BinaryWriter(stream);
        writer.Write("RIFF"u8);
        writer.Write(36 + dataLength);
        writer.Write("WAVE"u8);
        writer.Write("fmt "u8);
        writer.Write(16);
        writer.Write((short)1);
        writer.Write(channels);
        writer.Write(sampleRate);
        writer.Write(sampleRate * channels * bitsPerSample / 8);
        writer.Write((short)(channels * bitsPerSample / 8));
        writer.Write(bitsPerSample);
        writer.Write("data"u8);
        writer.Write(dataLength);
        writer.Write(new byte[dataLength]);
        return wav;
    }

    private sealed class AudioShapeTranscriber : ITranscriber
    {
        public WaveFormat? WaveFormat { get; private set; }
        public string? Language { get; private set; }

        public Task<TranscriptionResult> TranscribeAsync(
            Stream audio,
            string language,
            CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();
            using var reader = new WaveFileReader(audio);
            WaveFormat = reader.WaveFormat;
            Language = language;
            return Task.FromResult(new TranscriptionResult(
                "Konverterad text.",
                language,
                "Test",
                "1",
                reader.TotalTime));
        }
    }

    private sealed record TestHost(WebApplication App, HttpClient Client) : IAsyncDisposable
    {
        public async ValueTask DisposeAsync()
        {
            Client.Dispose();
            await App.DisposeAsync();
        }
    }
}
