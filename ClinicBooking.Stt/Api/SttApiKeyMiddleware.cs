using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Mvc;

namespace ClinicBooking.Stt;

public static class SttApiKeyMiddleware
{
    public static IApplicationBuilder UseSttApiKey(
        this IApplicationBuilder app,
        string? configuredApiKey)
    {
        if (string.IsNullOrWhiteSpace(configuredApiKey))
        {
            return app;
        }

        app.Use(async (context, next) =>
        {
            if (HttpMethods.IsPost(context.Request.Method) &&
                context.Request.Path == SttRoutes.Transcribe)
            {
                var suppliedKey = context.Request.Headers["X-Api-Key"].ToString();
                var expectedBytes = Encoding.UTF8.GetBytes(configuredApiKey);
                var suppliedBytes = Encoding.UTF8.GetBytes(suppliedKey);
                if (expectedBytes.Length != suppliedBytes.Length ||
                    !CryptographicOperations.FixedTimeEquals(expectedBytes, suppliedBytes))
                {
                    context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                    await context.Response.WriteAsJsonAsync(new ProblemDetails
                    {
                        Status = StatusCodes.Status401Unauthorized,
                        Title = "API-nyckel saknas eller är ogiltig.",
                        Detail = "Ange en giltig API-nyckel för transkribering."
                    });
                    return;
                }
            }

            await next();
        });

        return app;
    }
}
