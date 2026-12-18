namespace ClinicBooking.Application.Patients;

public interface IBookingPatientLookup
{
    Task<BookingPatientDoctor?> GetDoctorAsync(
        int bookingPatientId,
        CancellationToken cancellationToken);
}

public sealed record BookingPatientDoctor(
    int DoctorId,
    string? DoctorName);

public sealed class MissingBookingPatientLookup : IBookingPatientLookup
{
    public Task<BookingPatientDoctor?> GetDoctorAsync(
        int bookingPatientId,
        CancellationToken cancellationToken) =>
        Task.FromResult<BookingPatientDoctor?>(null);
}
