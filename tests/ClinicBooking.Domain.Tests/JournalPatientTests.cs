using ClinicBooking.Domain.Journal;
using Xunit;

namespace ClinicBooking.Domain.Tests;

public class JournalPatientTests
{
    [Theory]
    [InlineData("199001010017")]
    [InlineData("199001610014")]
    public void CreatesSeparatePatientForPersonalAndCoordinationNumber(string number)
    {
        var id = Guid.NewGuid();
        var result = JournalPatient.Create(id, PersonNumber.Create(number).Value, "Test", "Person",
            new DateOnly(1990, 1, 1), DateTimeOffset.UtcNow, "test-user");

        Assert.True(result.IsSuccess);
        Assert.Equal(id, result.Value!.Id);
        Assert.Equal(new DateOnly(1990, 1, 1), result.Value.BirthDate);
    }

    [Fact]
    public void RejectsMismatchedBirthDateWithoutCreatingPatient()
    {
        var result = JournalPatient.Create(Guid.NewGuid(), PersonNumber.Create("199001010017").Value,
            "Test", "Person", new DateOnly(1991, 1, 1), DateTimeOffset.UtcNow, "test-user");
        Assert.True(result.IsFailure);
        Assert.Null(result.Value);
    }

    [Fact]
    public void ReserveNumberDoesNotInferBirthDate()
    {
        var reserve = ReserveNumber.Create("999999999999");
        Assert.True(reserve.IsSuccess);
        Assert.True(ReserveNumber.Create("99999999999X").IsFailure);

        var patient = JournalPatient.Create(Guid.NewGuid(), reserve.Value, "Test", "Person",
            new DateOnly(1990, 1, 1), DateTimeOffset.UtcNow, "test-user");
        Assert.True(patient.IsSuccess);
        Assert.IsType<ReserveNumber>(patient.Value!.Identifier);
    }

    [Fact]
    public void PatientChangesAreAuditedAndBlockedAfterSoftDelete()
    {
        var now = DateTimeOffset.UtcNow;
        var patient = JournalPatient.Create(Guid.NewGuid(), PersonNumber.Create("199001010017").Value,
            "Test", "Person", new DateOnly(1990, 1, 1), now, "test-user").Value!;
        var contact = new PatientContact(null, null, null, null, null, null, null, null, false);

        Assert.True(patient.UpdateContact(contact, "test-user", now.AddMinutes(-1)).IsFailure);
        Assert.True(patient.UpdateContact(contact, "test-user", now.AddMinutes(1)).IsSuccess);
        Assert.Equal("test-user", patient.ModifiedBy);
        Assert.True(patient.SoftDelete("test-user", now.AddMinutes(2)).IsSuccess);
        Assert.True(patient.UpdateContact(contact, "test-user", now.AddMinutes(3)).IsFailure);
        Assert.Equal(contact, patient.Contact);
    }

    [Fact]
    public void DemographicsRequiresInterpreterLanguageWhenNeeded()
    {
        var now = DateTimeOffset.UtcNow;
        var patient = JournalPatient.Create(Guid.NewGuid(), PersonNumber.Create("199001010017").Value,
            "Test", "Person", new DateOnly(1990, 1, 1), now, "test-user").Value!;
        var details = new PatientDemographics(null, null, LegalSex.Unknown, null, null, null, null,
            true, null, null, false, false);

        Assert.True(patient.UpdateDemographics(details, "test-user", now).IsFailure);
        Assert.Null(patient.Demographics);
        Assert.True(patient.UpdateDemographics(details with { InterpreterLanguage = "sv" }, "test-user", now).IsSuccess);
    }

    [Fact]
    public void FlagsAndRepresentativesRequireValidPeriods()
    {
        var now = DateTimeOffset.UtcNow;
        var patient = JournalPatient.Create(Guid.NewGuid(), PersonNumber.Create("199001010017").Value,
            "Test", "Person", new DateOnly(1990, 1, 1), now, "test-user").Value!;
        var from = new DateOnly(2024, 1, 2);
        var flag = new PatientFlag(Guid.NewGuid(), PatientFlagType.FallRisk, "test", from, from.AddDays(-1));
        var representative = new PatientRepresentative("Test", RepresentativeType.Proxy, null, from, from.AddDays(-1));

        Assert.True(patient.AddFlag(flag, "test-user", now).IsFailure);
        Assert.True(patient.AddRepresentative(representative, "test-user", now).IsFailure);
        flag = flag with { ValidTo = from };
        Assert.True(patient.AddFlag(flag, "test-user", now).IsSuccess);
        Assert.True(patient.AddFlag(flag, "test-user", now).IsFailure);
        Assert.Single(patient.Flags);
    }
}
