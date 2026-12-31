using ClinicBooking.Application.Patients;
using ClinicBooking.Domain.Journal;
using ClinicBooking.Infrastructure.Journal;
using Microsoft.EntityFrameworkCore;

namespace ClinicBooking.Infrastructure.Patients;

public sealed class BookingPatientSync(
    ClinicDbContext bookingDb,
    PatientDbContext patientDb) : IBookingPatientSync
{
    private const string SystemUser = "patient-sync";

    public async Task ReconcileAsync(CancellationToken cancellationToken)
    {
        var doctor = await bookingDb.Doctors
            .Include(item => item.Department)
            .OrderBy(item => item.Id)
            .FirstOrDefaultAsync(cancellationToken);
        if (doctor is null)
        {
            var department = await bookingDb.Departments
                .OrderBy(item => item.Id)
                .FirstOrDefaultAsync(cancellationToken);
            if (department is null)
            {
                department = new Department
                {
                    Name = "Allmänmedicin",
                    Description = "Standardavdelning för synkroniserade patienter."
                };
                bookingDb.Departments.Add(department);
                await bookingDb.SaveChangesAsync(cancellationToken);
            }

            doctor = new Doctor
            {
                Name = "Standardläkare",
                Specialty = "Allmänmedicin",
                Email = "ansvarig@clinic.local",
                PhoneNumber = "Ej angivet",
                DepartmentId = department.Id,
                IsAvailable = true 
            };
            bookingDb.Doctors.Add(doctor);
            await bookingDb.SaveChangesAsync(cancellationToken);
        }

        var journals = await patientDb.Patients
            .IgnoreQueryFilters()
            .ToListAsync(cancellationToken);
        foreach (var journal in journals.Where(item => !item.BookingPatientId.HasValue))
        {
            var existing = await bookingDb.Patients
                .FirstOrDefaultAsync(
                    patient =>
                        patient.Name == journal.FirstName + " " + journal.LastName &&
                        patient.DateOfBirth.Date == journal.BirthDate.ToDateTime(TimeOnly.MinValue),
                    cancellationToken);
            if (existing is null)
            {
                existing = new Patient
                {
                    Name = $"{journal.FirstName} {journal.LastName}",
                    DateOfBirth = journal.BirthDate.ToDateTime(TimeOnly.MinValue),
                    Email = journal.Contact?.Email ?? string.Empty,
                    PhoneNumber = journal.Contact?.MobilePhone ?? string.Empty,
                    ResponsiblePhysician = doctor.Id
                };
                bookingDb.Patients.Add(existing);
                await bookingDb.SaveChangesAsync(cancellationToken);
            }

            var linked = journal.LinkBookingPatient(existing.Id);
            if (linked.IsFailure)
                throw new InvalidOperationException(linked.Error!.Message);
        }

        await patientDb.SaveChangesAsync(cancellationToken);

        var bookings = await bookingDb.Patients.ToListAsync(cancellationToken);
        foreach (var booking in bookings)
        {
            await UpsertFromBookingAsync(booking, cancellationToken);
        }
    }

    public async Task UpsertFromBookingAsync(
        Patient patient,
        CancellationToken cancellationToken)
    {
        var journal = await patientDb.Patients
            .IgnoreQueryFilters()
            .SingleOrDefaultAsync(
                item => item.BookingPatientId == patient.Id,
                cancellationToken);
        var (firstName, lastName) = SplitName(patient.Name);
        var doctor = await bookingDb.Doctors
            .AsNoTracking()
            .Include(item => item.Department)
            .SingleOrDefaultAsync(
                item => item.Id == patient.ResponsiblePhysician,
                cancellationToken)
            ?? throw new InvalidOperationException(
                $"Ansvarig läkare {patient.ResponsiblePhysician} finns inte.");
        var now = DateTimeOffset.UtcNow;
        var contact = new PatientContact(
            null, null, null, patient.PhoneNumber, null, null,
            patient.Email, "Telefon", false);
        var care = new PatientCareRelationship(
            doctor.Department?.Name, doctor.Name, doctor.Name, null);

        if (journal is null)
        {
            var reserve = await CreateReserveNumberAsync(patient.Id, cancellationToken);
            var created = JournalPatient.Create(
                Guid.NewGuid(),
                reserve,
                firstName,
                lastName,
                DateOnly.FromDateTime(patient.DateOfBirth),
                now,
                SystemUser,
                true);
            if (created.IsFailure)
                throw new InvalidOperationException(created.Error!.Message);

            journal = created.Value!;
            var linked = journal.LinkBookingPatient(patient.Id);
            if (linked.IsFailure)
                throw new InvalidOperationException(linked.Error!.Message);
            patientDb.Patients.Add(journal);
        }

        var updated = journal.UpdateBookingDetails(
            firstName, lastName, DateOnly.FromDateTime(patient.DateOfBirth),
            contact, care, SystemUser, EnsureChangedAt(journal, now));
        if (updated.IsFailure)
            throw new InvalidOperationException(updated.Error!.Message);

        await patientDb.SaveChangesAsync(cancellationToken);
    }

    public async Task DeleteFromBookingAsync(
        int bookingPatientId,
        CancellationToken cancellationToken)
    {
        var journal = await patientDb.Patients
            .IgnoreQueryFilters()
            .SingleOrDefaultAsync(
                item => item.BookingPatientId == bookingPatientId,
                cancellationToken);
        if (journal is null)
            return;

        var deleted = journal.SoftDelete(
            SystemUser,
            EnsureChangedAt(journal, DateTimeOffset.UtcNow));
        if (deleted.IsFailure)
            throw new InvalidOperationException(deleted.Error!.Message);
        await patientDb.SaveChangesAsync(cancellationToken);
    }

    private async Task<ReserveNumber> CreateReserveNumberAsync(
        int patientId,
        CancellationToken cancellationToken)
    {
        var value = (990_000_000_000L + patientId).ToString();
        var usedValues = await patientDb.Patients.IgnoreQueryFilters()
            .Select(item => item.Identifier)
            .ToListAsync(cancellationToken);
        while (usedValues.Any(identifier => identifier.Value == value))
        {
            value = (long.Parse(value) + 1).ToString();
        }

        var reserve = ReserveNumber.Create(value);
        if (reserve.IsFailure)
            throw new InvalidOperationException(reserve.Error!.Message);
        return reserve.Value!;
    }

    private static DateTimeOffset EnsureChangedAt(
        JournalPatient patient,
        DateTimeOffset now) =>
        patient.ModifiedAt.HasValue && now < patient.ModifiedAt.Value
            ? patient.ModifiedAt.Value
            : now;

    private static (string FirstName, string LastName) SplitName(string name)
    {
        var parts = name.Trim().Split(' ', 2, StringSplitOptions.RemoveEmptyEntries);
        return parts.Length == 1 ? (parts[0], "Okänt") : (parts[0], parts[1]);
    }
}
