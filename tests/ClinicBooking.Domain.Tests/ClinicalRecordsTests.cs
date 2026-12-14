using ClinicBooking.Domain.Journal;
using Xunit;

namespace ClinicBooking.Domain.Tests;

public class ClinicalRecordsTests
{
    [Fact]
    public void VisitRejectsNonUtcOrReversedTimes()
    {
        var now = DateTimeOffset.UtcNow;
        var patientId = Guid.NewGuid();
        Assert.True(Visit.Create(patientId, "visit", "reason", null, "clinician", now,
            now.AddMinutes(-1), VisitStatus.Completed, now, "clinician").IsFailure);
        Assert.True(Visit.Create(patientId, "visit", "reason", null, "clinician",
            now.ToOffset(TimeSpan.FromHours(1)), null, VisitStatus.Planned, now, "clinician").IsFailure);
    }

    [Fact]
    public void AllergyCanBeReplacedOnlyWithSamePatient()
    {
        var now = DateTimeOffset.UtcNow;
        var id = Guid.NewGuid();
        var original = Allergy.Create(id, null, "test", null, "reaction", null,
            AllergyStatus.Active, new DateOnly(2024, 1, 1), now, "clinician").Value!;
        var replacement = Allergy.Create(id, null, "test", null, "updated", null,
            AllergyStatus.Active, new DateOnly(2024, 1, 1), now.AddMinutes(1), "clinician").Value!;
        var other = Allergy.Create(Guid.NewGuid(), null, "test", null, "other", null,
            AllergyStatus.Active, new DateOnly(2024, 1, 1), now.AddMinutes(1), "clinician").Value!;

        Assert.True(original.ReplaceWith(other).IsFailure);
        Assert.True(original.ReplaceWith(replacement).IsSuccess);
        Assert.Equal("reaction", original.Reaction);
        Assert.Equal(replacement.Id, original.ReplacedById);
    }

    [Fact]
    public void MeasurementRetainsCompositeValuesAndRequiresUtcTime()
    {
        var now = DateTimeOffset.UtcNow;
        var patientId = Guid.NewGuid();
        var result = Measurement.Create(patientId, null, "pressure", "120/80", "mmHg",
            null, null, now, now, "clinician");
        Assert.True(result.IsSuccess);
        Assert.Equal("120/80", result.Value!.Value);
        Assert.True(Measurement.Create(patientId, null, "pressure", "120/80", "mmHg",
            null, null, now.ToOffset(TimeSpan.FromHours(1)), now, "clinician").IsFailure);
    }

    [Fact]
    public void ProcedureRequiresCodeAndPreservesItOnReplacement()
    {
        var now = DateTimeOffset.UtcNow;
        var patientId = Guid.NewGuid();
        Assert.True(Procedure.Create(patientId, null, "", "description", "clinician", now,
            now, "clinician").IsFailure);

        var original = Procedure.Create(patientId, null, "AB001", "description", "clinician",
            now, now, "clinician").Value!;
        var replacement = Procedure.Create(patientId, null, "AB002", "updated", "clinician",
            now, now.AddMinutes(1), "clinician").Value!;
        Assert.True(original.ReplaceWith(replacement).IsSuccess);
        Assert.Equal("AB001", original.Code);
    }

    [Fact]
    public void AuditEventRequiresPatientActorAndUtcTime()
    {
        var now = DateTimeOffset.UtcNow;
        Assert.True(AuditLog.Create(Guid.Empty, "user", "read", "record", AuditOutcome.Succeeded, now).IsFailure);
        Assert.True(AuditLog.Create(Guid.NewGuid(), "user", "read", "record", AuditOutcome.Succeeded,
            now.ToOffset(TimeSpan.FromHours(1))).IsFailure);
        var result = AuditLog.Create(Guid.NewGuid(), "user", "read", "record", AuditOutcome.Denied, now);
        Assert.True(result.IsSuccess);
        Assert.Equal(AuditOutcome.Denied, result.Value!.Outcome);
    }

    [Fact]
    public void VaccinationRequiresUtcAndAnAdministrator()
    {
        var now = DateTimeOffset.UtcNow;
        var patientId = Guid.NewGuid();
        Assert.True(Vaccination.Create(patientId, null, "test", null, null, "", now, now, "user").IsFailure);
        Assert.True(Vaccination.Create(patientId, null, "test", null, null, "user",
            now.ToOffset(TimeSpan.FromHours(1)), now, "user").IsFailure);
        Assert.True(Vaccination.Create(patientId, null, "test", null, null, "user", now, now, "user").IsSuccess);
    }

    [Fact]
    public void ReferralAndDocumentRejectMissingRequiredData()
    {
        var now = DateTimeOffset.UtcNow;
        var patientId = Guid.NewGuid();
        Assert.True(Referral.Create(patientId, null, "", "reason", ReferralStatus.Draft, now, now, "user").IsFailure);
        Assert.True(Referral.Create(patientId, null, "recipient", "reason",
            (ReferralStatus)100, now, now, "user").IsFailure);
        Assert.True(Document.Create(patientId, null, "title", "text/plain", "", now, "user").IsFailure);
        Assert.True(Document.Create(patientId, null, "title", "text/plain", "key", now, "user").IsSuccess);
    }
}
