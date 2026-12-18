using ClinicBooking.Domain.Journal;

namespace ClinicBooking.Application.Patients;

public interface IBookingPatientSync
{
    Task ReconcileAsync(CancellationToken cancellationToken);
    Task UpsertFromBookingAsync(Patient patient, CancellationToken cancellationToken);
    Task DeleteFromBookingAsync(int bookingPatientId, CancellationToken cancellationToken);
}

public sealed record UnifiedPatient(
    int BookingPatientId,
    Guid JournalPatientId,
    string Name,
    DateTime BirthDate,
    int ResponsiblePhysician,
    string? ResponsiblePhysicianName);
