using ClinicBooking.Application.Patients;

namespace ClinicBooking.Infrastructure.Patients;

public sealed class BookingPatientLookup(
    IPatientRepository patientRepository,
    IDoctorRepository doctorRepository) : IBookingPatientLookup
{
    public async Task<BookingPatientDoctor?> GetDoctorAsync(
        int bookingPatientId,
        CancellationToken cancellationToken)
    {
        var patient = await patientRepository.GetByIdAsync(bookingPatientId);
        if (patient is null)
            return null;

        var doctor = await doctorRepository.GetByIdAsync(
            patient.ResponsiblePhysician);
        return new BookingPatientDoctor(
            patient.ResponsiblePhysician,
            doctor?.Name);
    }
}
