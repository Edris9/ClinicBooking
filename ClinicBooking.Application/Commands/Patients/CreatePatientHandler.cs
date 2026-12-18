using MediatR;
using AutoMapper;

using System;
using ClinicBooking.Application.Patients;


public class CreatePatientHandler : IRequestHandler<CreatePatientCommand, int>
{
    private readonly IPatientRepository _patientRepository;
    private readonly IDoctorRepository _doctorRepository;
    private readonly IBookingPatientSync _patientSync;
    public CreatePatientHandler(
        IPatientRepository patientRepository,
        IDoctorRepository doctorRepository,
        IBookingPatientSync patientSync)
    {
        _patientRepository = patientRepository;
        _doctorRepository = doctorRepository;
        _patientSync = patientSync;
    }
    public async Task<int> Handle(CreatePatientCommand command, CancellationToken cancellationToken)
    {
        if (await _doctorRepository.GetByIdAsync(command.ResponsiblePhysician) is null)
            throw new ArgumentException(
                "Ansvarig läkare måste finnas.",
                nameof(command.ResponsiblePhysician));

        var patient = new Patient
        {
            Name = command.Name,
            DateOfBirth = command.DateOfBirth,
            Email = command.Email,
            PhoneNumber = command.PhoneNumber,
            ResponsiblePhysician = command.ResponsiblePhysician
        };

        await _patientRepository.AddAsync(patient);
        await _patientSync.UpsertFromBookingAsync(patient, cancellationToken);
        return patient.Id;
    }
}
