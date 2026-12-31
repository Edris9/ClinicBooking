using ClinicBooking.Ai;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Options;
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
                    IFormFile audio,
                    IAudioTranscriptionService service,
                    CancellationToken cancellationToken) =>
                    TypedResults.Ok(await service.TranscribeAsync(audio, cancellationToken)))
            .DisableAntiforgery()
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
}
