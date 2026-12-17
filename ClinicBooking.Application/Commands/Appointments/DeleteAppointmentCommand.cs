using MediatR;

public sealed class DeleteAppointmentCommand(int appointmentId) : IRequest
{
    public int AppointmentId { get; } = appointmentId;
}
