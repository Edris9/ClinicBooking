using Microsoft.Extensions.Options;
using NAudio.Wave;
using NAudio.Wave.SampleProviders;
using Whisper.net.LibraryLoader;
using System.Runtime.InteropServices;

namespace ClinicBooking.Stt;

public interface IAudioTranscriptionService
{
    Task<TranscriptionResponse> TranscribeAsync(
        Stream audio,
        string contentType,
        string fileName,
        CancellationToken cancellationToken);
}

public sealed class AudioTranscriptionService(
    ITranscriber transcriber,
    IOptions<TranscriptionOptions> transcriptionOptions,
    IOptions<SttOptions> sttOptions) : IAudioTranscriptionService, IDisposable
{
    private readonly SemaphoreSlim _transcriptionQueue = new(1, 1);

    public async Task<TranscriptionResponse> TranscribeAsync(
        Stream audio,
        string contentType,
        string fileName,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(audio);

        var limits = sttOptions.Value;
        await using var uploadedAudio = new MemoryStream();
        await CopyAudioToMemoryAsync(
            audio,
            uploadedAudio,
            limits.MaxFileBytes,
            cancellationToken);
        if (uploadedAudio.Length == 0)
        {
            throw new InvalidAudioException();
        }

        uploadedAudio.Position = 0;
        var normalizedClip = NormalizeAudio(
            uploadedAudio,
            contentType,
            fileName,
            limits.MaxDurationSeconds,
            cancellationToken);
        await using var normalizedAudio = normalizedClip.Stream;
        await _transcriptionQueue.WaitAsync(cancellationToken);
        try
        {
            EnsureModelAvailable();
            var transcription = await transcriber.TranscribeAsync(
                normalizedAudio,
                SttOptions.SwedishLanguage,
                cancellationToken);
            if (string.IsNullOrWhiteSpace(transcription.Text))
            {
                throw new EmptyTranscriptionException();
            }

            return new TranscriptionResponse(
                transcription.Text.Trim(),
                normalizedClip.DurationMs,
                GetRuntime());
        }
        finally
        {
            _transcriptionQueue.Release();
        }
    }

    private static async Task CopyAudioToMemoryAsync(
        Stream source,
        MemoryStream destination,
        int maxFileBytes,
        CancellationToken cancellationToken)
    {
        var buffer = new byte[81920];
        long totalBytes = 0;
        int bytesRead;
        while ((bytesRead = await source.ReadAsync(buffer, cancellationToken)) > 0)
        {
            if (totalBytes + bytesRead > maxFileBytes)
            {
                throw new AudioTooLargeException();
            }

            await destination.WriteAsync(
                buffer.AsMemory(0, bytesRead),
                cancellationToken);
            totalBytes += bytesRead;
        }
    }

    private void EnsureModelAvailable()
    {
        var configuration = transcriptionOptions.Value;
        if (configuration.Transcriber == TranscriptionProviders.Whisper &&
            !File.Exists(configuration.ModelPath))
        {
            throw new ModelUnavailableException();
        }
    }

    private string GetRuntime()
    {
        if (transcriptionOptions.Value.Transcriber == TranscriptionProviders.Fake)
        {
            return TranscriptionRuntimeNames.Fake;
        }

        return RuntimeOptions.LoadedLibrary switch
        {
            RuntimeLibrary.Cuda12 => TranscriptionRuntimeNames.Cuda12,
            RuntimeLibrary.Cpu => TranscriptionRuntimeNames.Cpu,
            _ => throw new InvalidOperationException(
                "Whisper.net rapporterade ingen laddad runtime.")
        };
    }

    private static (MemoryStream Stream, long DurationMs) NormalizeAudio(
        Stream audio,
        string contentType,
        string fileName,
        int maxDurationSeconds,
        CancellationToken cancellationToken)
    {
        try
        {
            return NormalizeAudioCore(
                audio,
                IsWaveAudio(contentType, fileName),
                maxDurationSeconds,
                cancellationToken);
        }
        catch (Exception exception) when (
            exception is InvalidDataException or
                EndOfStreamException or
                ArgumentException or
                FormatException or
                NotSupportedException or
                COMException)
        {
            throw new InvalidAudioException();
        }
    }

    private static (MemoryStream Stream, long DurationMs) NormalizeAudioCore(
        Stream audio,
        bool isWaveAudio,
        int maxDurationSeconds,
        CancellationToken cancellationToken)
    {
        audio.Position = 0;
        using WaveStream reader = isWaveAudio
            ? new WaveFileReader(audio)
            : new StreamMediaFoundationReader(
                audio,
                new MediaFoundationReader.MediaFoundationReaderSettings());
        var samples = reader.ToSampleProvider();
        ISampleProvider mono = samples.WaveFormat.Channels switch
        {
            1 => samples,
            2 => new StereoToMonoSampleProvider(samples),
            _ => new DownmixToMonoSampleProvider(samples)
        };
        var resampled = mono.WaveFormat.SampleRate == SttOptions.SampleRate
            ? mono
            : new WdlResamplingSampleProvider(mono, SttOptions.SampleRate);
        var maxSamples = (long)SttOptions.SampleRate * maxDurationSeconds;
        var floatBuffer = new float[8192];
        var pcmBuffer = new short[floatBuffer.Length];
        var totalSamples = 0L;
        using var normalized = new MemoryStream();
        byte[] waveBytes;
        using (var writer = new WaveFileWriter(
            normalized,
            new WaveFormat(SttOptions.SampleRate, 16, 1)))
        {
            int read;
            while ((read = resampled.Read(floatBuffer, 0, floatBuffer.Length)) > 0)
            {
                cancellationToken.ThrowIfCancellationRequested();
                if (totalSamples + read > maxSamples)
                {
                    throw new AudioTooLongException();
                }

                for (var index = 0; index < read; index++)
                {
                    var sample = Math.Clamp(floatBuffer[index], -1f, 1f);
                    pcmBuffer[index] = (short)Math.Round(sample * short.MaxValue);
                }

                writer.WriteSamples(pcmBuffer, 0, read);
                totalSamples += read;
            }

            writer.Flush();
            waveBytes = normalized.ToArray();
        }

        if (totalSamples == 0)
        {
            throw new InvalidAudioException();
        }

        var durationMs = totalSamples * 1000 / SttOptions.SampleRate;
        return (new MemoryStream(waveBytes), durationMs);
    }

    private static bool IsWaveAudio(string contentType, string fileName) =>
        Path.GetExtension(fileName).Equals(".wav", StringComparison.OrdinalIgnoreCase) ||
        contentType.Equals("audio/wav", StringComparison.OrdinalIgnoreCase) ||
        contentType.Equals("audio/x-wav", StringComparison.OrdinalIgnoreCase) ||
        contentType.Equals("audio/wave", StringComparison.OrdinalIgnoreCase);

    public void Dispose() => _transcriptionQueue.Dispose();
}

internal sealed class DownmixToMonoSampleProvider(ISampleProvider source) : ISampleProvider
{
    private readonly int _channels = source.WaveFormat.Channels;
    private readonly float[] _sourceBuffer = new float[8192];

    public WaveFormat WaveFormat { get; } =
        WaveFormat.CreateIeeeFloatWaveFormat(source.WaveFormat.SampleRate, 1);

    public int Read(float[] buffer, int offset, int count)
    {
        var requestedFrames = Math.Min(count, _sourceBuffer.Length / _channels);
        var sourceSamplesRead = source.Read(_sourceBuffer, 0, requestedFrames * _channels);
        var framesRead = sourceSamplesRead / _channels;

        for (var frame = 0; frame < framesRead; frame++)
        {
            var sum = 0f;
            for (var channel = 0; channel < _channels; channel++)
            {
                sum += _sourceBuffer[frame * _channels + channel];
            }

            buffer[offset + frame] = sum / _channels;
        }

        return framesRead;
    }
}

public static class TranscriptionRuntimeNames
{
    public const string Cuda12 = "Cuda12";
    public const string Cpu = "Cpu";
    public const string Fake = "Fake";
    public const string NotLoaded = "NotLoaded";
}

public sealed class AudioTooLargeException : Exception { }
public sealed class AudioTooLongException : Exception { }
public sealed class InvalidAudioException : Exception { }
public sealed class EmptyTranscriptionException : Exception { }
public sealed class ModelUnavailableException : Exception { }
