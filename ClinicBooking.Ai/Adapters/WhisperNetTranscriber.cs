using System.Text;
using ClinicBooking.Ai.Ports;
using ClinicBooking.SharedKernel;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Whisper.net;
using Whisper.net.LibraryLoader;

namespace ClinicBooking.Ai.Adapters;

/// <summary>Transcribes 16 kHz mono WAV audio with Whisper.net.</summary>
/// <param name="options">The transcription configuration.</param>
public sealed class WhisperNetTranscriber(
    IOptions<TranscriptionOptions> options,
    ILogger<WhisperNetTranscriber> logger) : ITranscriber, IDisposable
{
    private readonly SemaphoreSlim _transcriptionLock = new(1, 1);
    private WhisperFactory? _factory;
    private bool _runtimeLogged;

    /// <inheritdoc />
    public async Task<Result<TranscriptionResult>> TranscribeAsync(
        Stream audio,
        string language,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(audio);
        cancellationToken.ThrowIfCancellationRequested();

        var configuration = options.Value;
        if (!TranscriptionModelPath.Exists(configuration.ModelPath))
        {
            return Result<TranscriptionResult>.Failure(
                new Error("Transcription.ModelNotConfigured", "Modell ej konfigurerad"));
        }

        await _transcriptionLock.WaitAsync(cancellationToken);
        try
        {
            _factory ??= WhisperFactory.FromPath(
                configuration.ModelPath,
                new WhisperFactoryOptions { UseGpu = configuration.UseGpu });
            if (!_runtimeLogged)
            {
                var runtime = RuntimeOptions.LoadedLibrary
                    ?? throw new InvalidOperationException(
                        "Whisper.net did not report the loaded runtime.");
                logger.LogInformation("Whisper runtime loaded: {Runtime}", runtime);
                _runtimeLogged = true;
            }

            using var processor = _factory.CreateBuilder()
                .WithLanguage(string.IsNullOrWhiteSpace(language)
                    ? configuration.Language
                    : language)
                .Build();

            var text = new StringBuilder();
            var duration = TimeSpan.Zero;
            await foreach (var segment in processor.ProcessAsync(audio)
                .WithCancellation(cancellationToken))
            {
                text.Append(segment.Text);
                if (segment.End > duration)
                {
                    duration = segment.End;
                }
            }

            return Result<TranscriptionResult>.Success(new TranscriptionResult(
                text.ToString().Trim(),
                string.IsNullOrWhiteSpace(language) ? configuration.Language : language,
                Path.GetFileNameWithoutExtension(configuration.ModelPath),
                "GGML",
                duration));
        }
        finally
        {
            _transcriptionLock.Release();
        }
    }

    /// <inheritdoc />
    public void Dispose()
    {
        _factory?.Dispose();
        _transcriptionLock.Dispose();
    }
}
