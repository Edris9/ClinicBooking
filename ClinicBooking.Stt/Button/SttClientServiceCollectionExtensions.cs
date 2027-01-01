using Microsoft.Extensions.DependencyInjection;

namespace ClinicBooking.Stt.Button;

public static class SttClientServiceCollectionExtensions
{
    public static IServiceCollection AddSttClient(
        this IServiceCollection services,
        string url,
        string? apiKey = null)
    {
        ArgumentNullException.ThrowIfNull(services);
        if (!Uri.TryCreate(url, UriKind.Absolute, out var serviceUri) ||
            (serviceUri.Scheme != Uri.UriSchemeHttp &&
             serviceUri.Scheme != Uri.UriSchemeHttps) ||
            serviceUri.AbsolutePath != "/" ||
            !string.IsNullOrEmpty(serviceUri.Query) ||
            !string.IsNullOrEmpty(serviceUri.Fragment))
        {
            throw new ArgumentException(
                "STT URL must be an absolute HTTP or HTTPS URL without a query or fragment.",
                nameof(url));
        }

        services.AddSingleton(new SttClientOptions(url.TrimEnd('/'), apiKey));
        return services;
    }
}
