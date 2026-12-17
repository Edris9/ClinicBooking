namespace ClinicBooking.Web.Features.Dictation;

public interface IConversationSession
{
    Task StartAsync(Guid patientId, CancellationToken cancellationToken = default);
}
