using Moq;
using Xunit;
using ClinicBooking.Application.Patients;

public sealed class BookingBackendIntegrationTests
{
    [Fact]
    public async Task CreatePatientPreservesResponsiblePhysicianId()
    {
        Patient? savedPatient = null;
        var repository = new Mock<IPatientRepository>();
        repository.Setup(instance => instance.AddAsync(It.IsAny<Patient>()))
            .Callback<Patient>(patient => savedPatient = patient)
            .Returns(Task.CompletedTask);
        var doctorRepository = new Mock<IDoctorRepository>();
        doctorRepository.Setup(instance => instance.GetByIdAsync(42))
            .ReturnsAsync(new Doctor { Id = 42 });
        var sync = new Mock<IBookingPatientSync>();
        var handler = new CreatePatientHandler(
            repository.Object,
            doctorRepository.Object,
            sync.Object);
        var command = new CreatePatientCommand
        {
            Name = "Test Patient",
            DateOfBirth = new DateTime(1990, 1, 1),
            Email = "patient@example.test",
            PhoneNumber = "0700000000",
            ResponsiblePhysician = 42
        };

        await handler.Handle(command, CancellationToken.None);

        Assert.NotNull(savedPatient);
        Assert.Equal(42, savedPatient.ResponsiblePhysician);
        sync.Verify(
            instance => instance.UpsertFromBookingAsync(
                savedPatient,
                It.IsAny<CancellationToken>()),
            Times.Once);
        repository.Verify(
            instance => instance.AddAsync(It.IsAny<Patient>()),
            Times.Once);
    }

    [Fact]
    public async Task CreatePatientRejectsMissingResponsiblePhysician()
    {
        var repository = new Mock<IPatientRepository>();
        var doctorRepository = new Mock<IDoctorRepository>();
        doctorRepository.Setup(instance => instance.GetByIdAsync(999))
            .ReturnsAsync((Doctor?)null);
        var handler = new CreatePatientHandler(
            repository.Object,
            doctorRepository.Object,
            Mock.Of<IBookingPatientSync>());

        await Assert.ThrowsAsync<ArgumentException>(() =>
            handler.Handle(new CreatePatientCommand
            {
                Name = "Test Patient",
                Email = "patient@example.test",
                PhoneNumber = "0700000000",
                DateOfBirth = new DateTime(1990, 1, 1),
                ResponsiblePhysician = 999
            }, CancellationToken.None));

        repository.Verify(
            instance => instance.AddAsync(It.IsAny<Patient>()),
            Times.Never);
    }

    [Fact]
    public async Task DeleteAppointmentUsesBookingRepository()
    {
        var repository = new Mock<IAppointmentRepository>();
        repository.Setup(instance => instance.GetByIdAsync(7))
            .ReturnsAsync(new Appointment { Id = 7 });
        repository.Setup(instance => instance.DeleteAsync(7))
            .Returns(Task.CompletedTask);
        var handler = new DeleteAppointmentHandler(repository.Object);

        await handler.Handle(
            new DeleteAppointmentCommand(7),
            CancellationToken.None);

        repository.Verify(instance => instance.DeleteAsync(7), Times.Once);
    }

    [Theory]
    [InlineData(typeof(AppointmentsController))]
    [InlineData(typeof(PatientsController))]
    [InlineData(typeof(DoctorsController))]
    [InlineData(typeof(PaymentsController))]
    public void BookingControllerIsAvailableForIntegratedApplicationPart(Type controller)
    {
        Assert.Equal(typeof(AppointmentsController).Assembly, controller.Assembly);
    }
}
