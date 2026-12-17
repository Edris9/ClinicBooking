using System.Net.Http.Json;
using Microsoft.Extensions.Configuration;

namespace ClinicBooking.Infrastructure.Service;

public sealed class BrevoEmailService(
    HttpClient httpClient,
    IConfiguration configuration) : IEmailService
{
    private const string BrevoEndpoint = "https://api.brevo.com/v3/smtp/email";

    public async Task SendEmailAsync(
        string to,
        string subject,
        string body,
        CancellationToken cancellationToken = default)
    {
        var apiKey = configuration["Brevo:ApiKey"]
            ?? throw new InvalidOperationException("Brevo:ApiKey saknas i konfigurationen.");
        var senderEmail = configuration["Brevo:SenderEmail"]
            ?? throw new InvalidOperationException("Brevo:SenderEmail saknas i konfigurationen.");

        using var request = new HttpRequestMessage(HttpMethod.Post, BrevoEndpoint);
        request.Headers.Add("api-key", apiKey);
        request.Content = JsonContent.Create(new
        {
            sender = new { name = "Kliniken", email = senderEmail },
            to = new[] { new { email = to } },
            subject,
            htmlContent = body
        });

        using var response = await httpClient.SendAsync(request, cancellationToken);
        response.EnsureSuccessStatusCode();
    }
}
