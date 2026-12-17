using MediatR;
using AutoMapper;

using System;


public class CreatePatientHandler : IRequestHandler<CreatePatientCommand, int>
{
    private readonly IPatientRepository _patientRepository;
    private readonly IDoctorRepository _doctorRepository;
    public CreatePatientHandler(
        IPatientRepository patientRepository,
        IDoctorRepository doctorRepository)
    {
        _patientRepository = patientRepository;
        _doctorRepository = doctorRepository;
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
        return patient.Id;
    }
}
