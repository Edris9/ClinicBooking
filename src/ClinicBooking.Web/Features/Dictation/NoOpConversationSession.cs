using MudBlazor;

namespace ClinicBooking.Web.Features.Dictation;

public sealed class NoOpConversationSession(ISnackbar snackbar) : IConversationSession
{
    public Task StartAsync(Guid patientId, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        snackbar.Add("Ej kopplat ännu", Severity.Info);
        return Task.CompletedTask;
    }
}
