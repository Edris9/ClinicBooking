using MediatR;
using System;
using System.Threading;
using System.Threading.Tasks;
using ClinicBooking.Application.Patients;

public class UpdatePatientHandler : IRequestHandler<UpdatePatientCommand>
{
    private readonly IPatientRepository _patientRepository;
    private readonly IDoctorRepository _doctorRepository;
    private readonly IBookingPatientSync _patientSync;

    public UpdatePatientHandler(
        IPatientRepository patientRepository,
        IDoctorRepository doctorRepository,
        IBookingPatientSync patientSync)
    {
        _patientRepository = patientRepository;
        _doctorRepository = doctorRepository;
        _patientSync = patientSync;
    }

    public async Task Handle(UpdatePatientCommand request, CancellationToken cancellationToken)
    {
        var patient = await _patientRepository.GetByIdAsync(request.Id);
        if (patient == null)
            throw new Exception("Patient not found");
        if (await _doctorRepository.GetByIdAsync(request.ResponsiblePhysician) is null)
            throw new ArgumentException(
                "Ansvarig läkare måste finnas.",
                nameof(request.ResponsiblePhysician));

        patient.Name = request.Name;
        patient.Email = request.Email;
        patient.PhoneNumber = request.PhoneNumber;
        patient.DateOfBirth = request.DateOfBirth;
        patient.ResponsiblePhysician = request.ResponsiblePhysician;

        await _patientRepository.UpdateAsync(patient);
        await _patientSync.UpsertFromBookingAsync(patient, cancellationToken);
        
    }
}