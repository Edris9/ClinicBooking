using MediatR;
using AutoMapper;
using System;
using ClinicBooking.Application.Patients;

public class DeletePatientHandler : IRequestHandler<DeletePatientCommand>
{
    private readonly IPatientRepository _patientRepository;
    private readonly IBookingPatientSync _patientSync;
    public DeletePatientHandler(
        IPatientRepository patientRepository,
        IBookingPatientSync patientSync)
    {
        _patientRepository = patientRepository;
        _patientSync = patientSync;
    }
    public async Task Handle(DeletePatientCommand command, CancellationToken cancellationToken)
    {
        var patient = await _patientRepository.GetByIdAsync(command.Id);
        if (patient == null)
        {
            throw new Exception("Patient not found");
        }
        await _patientSync.DeleteFromBookingAsync(command.Id, cancellationToken);
        await _patientRepository.DeleteAsync(command.Id);
    }
}