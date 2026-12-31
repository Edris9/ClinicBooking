using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using ClinicBooking.Ai;

namespace ClinicBooking.Stt;

internal sealed class SttExceptionHandler(
    ILogger<SttExceptionHandler> logger) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
        var (statusCode, title, detail) = exception switch
        {
            AudioTooLargeException =>
                (StatusCodes.Status413PayloadTooLarge, "Ljudfilen är för stor.",
                    "Ljudklippet överskrider tjänstens filstorleksgräns."),
            AudioTooLongException =>
                (StatusCodes.Status413PayloadTooLarge, "Ljudklippet är för långt.",
                    "Ljudklippet överskrider tjänstens tidsgräns."),
            InvalidAudioException =>
                (StatusCodes.Status400BadRequest, "Ogiltigt ljudformat.",
                    "Skicka en giltig WAV-, WebM- eller Ogg-ljudfil."),
            EmptyTranscriptionException =>
                (StatusCodes.Status422UnprocessableEntity, "Ingen text hittades.",
                    "Ljudklippet innehöll ingen transkriberbar text."),
            ModelUnavailableException =>
                (StatusCodes.Status503ServiceUnavailable, "Whisper-modellen saknas.",
                    $"Konfigurera en befintlig modell med {TranscriptionOptions.ModelPathConfigurationKey}."),
            TranscriptionFailedException =>
                (StatusCodes.Status503ServiceUnavailable, "Transkriberingen misslyckades.",
                    "Transkriberingen kunde inte slutföras."),
            _ => (0, string.Empty, string.Empty)
        };

        if (statusCode == 0)
        {
            return false;
        }

        logger.LogWarning(
            "Rejected STT request with status {StatusCode}: {Title}",
            statusCode,
            title);
        httpContext.Response.StatusCode = statusCode;
        await httpContext.Response.WriteAsJsonAsync(new ProblemDetails
        {
            Status = statusCode,
            Title = title,
            Detail = detail,
            Instance = httpContext.Request.Path
        }, cancellationToken);
        return true;
    }
}
