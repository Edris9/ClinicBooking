using MediatR;

public sealed class DeleteAppointmentHandler(
    IAppointmentRepository appointmentRepository)
    : IRequestHandler<DeleteAppointmentCommand>
{
    public async Task Handle(
        DeleteAppointmentCommand request,
        CancellationToken cancellationToken)
    {
        var appointment = await appointmentRepository.GetByIdAsync(
            request.AppointmentId);
        if (appointment is null)
            throw new KeyNotFoundException("Appointment not found");

        await appointmentRepository.DeleteAsync(request.AppointmentId);
    }
}
