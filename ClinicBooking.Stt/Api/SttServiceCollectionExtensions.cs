using Microsoft.AspNetCore.Http.Features;
using System.Net;

namespace ClinicBooking.Stt;

public static class SttServiceCollectionExtensions
{
    public static IServiceCollection AddStt(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var options = configuration.GetSection(SttOptions.SectionName).Get<SttOptions>()
            ?? new SttOptions();
        services.AddOptions<SttOptions>()
            .Bind(configuration.GetSection(SttOptions.SectionName))
            .Validate(
                value => value.MaxFileBytes > 0 &&
                    value.MaxFileBytes <= int.MaxValue - SttOptions.MultipartOverheadBytes &&
                    value.MaxDurationSeconds > 0 &&
                    IsValidListenUrl(value.ListenUrl) &&
                    IsValidOrigin(value.AllowedOrigin),
                "STT-konfigurationens adresser och ljudgränser är ogiltiga.")
            .ValidateOnStart();
        services.Configure<FormOptions>(formOptions =>
            formOptions.MultipartBodyLengthLimit =
                options.MaxFileBytes + SttOptions.MultipartOverheadBytes);
        services.AddCors(cors =>
            cors.AddPolicy(SttOptions.CorsPolicy, policy =>
                policy.WithOrigins(options.AllowedOrigin)
                    .AllowAnyHeader()
                    .AllowAnyMethod()));
        services.AddProblemDetails();
        services.AddExceptionHandler<SttExceptionHandler>();
        services.AddSttTranscriber(configuration);
        services.AddSingleton<IAudioTranscriptionService, AudioTranscriptionService>();
        return services;
    }

    private static bool IsValidListenUrl(string value) =>
        Uri.TryCreate(value, UriKind.Absolute, out var address) &&
        address.Scheme == Uri.UriSchemeHttp &&
        (address.Host == IPAddress.Loopback.ToString() ||
         string.Equals(address.Host, "localhost", StringComparison.OrdinalIgnoreCase)) &&
        address.Port > 0 &&
        address.AbsolutePath == "/" &&
        string.IsNullOrEmpty(address.Query) &&
        string.IsNullOrEmpty(address.Fragment);

    private static bool IsValidOrigin(string value) =>
        Uri.TryCreate(value, UriKind.Absolute, out var origin) &&
        (origin.Scheme == Uri.UriSchemeHttp ||
         origin.Scheme == Uri.UriSchemeHttps) &&
        origin.AbsolutePath == "/" &&
        string.IsNullOrEmpty(origin.Query) &&
        string.IsNullOrEmpty(origin.Fragment);
}
