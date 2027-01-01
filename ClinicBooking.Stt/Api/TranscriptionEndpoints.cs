using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Options;
using Microsoft.Net.Http.Headers;
using Whisper.net.LibraryLoader;

namespace ClinicBooking.Stt;

public static class TranscriptionEndpoints
{
    public static IEndpointRouteBuilder MapTranscriptionEndpoints(
        this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapPost(
                SttRoutes.Transcribe,
                async Task<Ok<TranscriptionResponse>> (
                    HttpRequest request,
                    IAudioTranscriptionService service,
                    CancellationToken cancellationToken) =>
                    TypedResults.Ok(await TranscribeRequestAsync(
                        request,
                        service,
                        cancellationToken)))
            .WithName("TranscribeAudio")
            .WithSummary("Transkribera ett ljudklipp")
            .WithDescription(
                "Tar emot ljud, normaliserar det till 16 kHz mono PCM och returnerar text.")
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status413PayloadTooLarge)
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity)
            .ProducesProblem(StatusCodes.Status503ServiceUnavailable);

        endpoints.MapGet(
                SttRoutes.Health,
                async Task<Ok<TranscriptionHealthResponse>> (
                    IOptions<TranscriptionOptions> transcriptionOptions,
                    HealthCheckService healthCheckService,
                    CancellationToken cancellationToken) =>
                {
                    var options = transcriptionOptions.Value;
                    var whisperSelected =
                        options.Transcriber == TranscriptionProviders.Whisper;
                    var healthReport = await healthCheckService.CheckHealthAsync(
                        registration => registration.Name == TranscriberHealthCheck.Name,
                        cancellationToken);
                    var transcriberHealth =
                        healthReport.Entries[TranscriberHealthCheck.Name];
                    var modelExists = (bool)transcriberHealth.Data["modelExists"];
                    var runtime = options.Transcriber == TranscriptionProviders.Fake
                        ? TranscriptionRuntimeNames.Fake
                        : RuntimeOptions.LoadedLibrary switch
                        {
                            RuntimeLibrary.Cuda12 => TranscriptionRuntimeNames.Cuda12,
                            RuntimeLibrary.Cpu => TranscriptionRuntimeNames.Cpu,
                            _ => TranscriptionRuntimeNames.NotLoaded
                        };

                    return TypedResults.Ok(new TranscriptionHealthResponse(
                        (string)transcriberHealth.Data["provider"],
                        whisperSelected
                            ? modelExists ? "Available" : "Missing"
                            : "NotRequired",
                        runtime));
                })
            .WithName("GetSttHealth")
            .WithSummary("Visa STT-tjänstens status")
            .WithDescription(
                "Visar vald provider, modellstatus och aktiv runtime utan att ladda modellen.");

        return endpoints;
    }

    private static async Task<TranscriptionResponse> TranscribeRequestAsync(
        HttpRequest request,
        IAudioTranscriptionService service,
        CancellationToken cancellationToken)
    {
        if (!MediaTypeHeaderValue.TryParse(request.ContentType, out var mediaType) ||
            !string.Equals(
                mediaType.MediaType.Value,
                "multipart/form-data",
                StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidAudioException();
        }

        var boundary = HeaderUtilities.RemoveQuotes(mediaType.Boundary).Value;
        if (string.IsNullOrWhiteSpace(boundary))
        {
            throw new InvalidAudioException();
        }

        var reader = new MultipartReader(boundary, request.Body);
        MultipartSection? section;
        while ((section = await reader.ReadNextSectionAsync(cancellationToken)) is not null)
        {
            if (!ContentDispositionHeaderValue.TryParse(
                    section.ContentDisposition,
                    out var contentDisposition) ||
                !string.Equals(
                    HeaderUtilities.RemoveQuotes(contentDisposition.Name).Value,
                    "audio",
                    StringComparison.Ordinal))
            {
                continue;
            }

            var fileNameSegment = contentDisposition.FileNameStar.HasValue
                ? contentDisposition.FileNameStar
                : contentDisposition.FileName;
            var fileName = HeaderUtilities.RemoveQuotes(fileNameSegment).Value ?? string.Empty;
            return await service.TranscribeAsync(
                section.Body,
                section.ContentType ?? string.Empty,
                fileName,
                cancellationToken);
        }

        throw new InvalidAudioException();
    }
}
