using ClinicBooking.Domain.Journal;
using Xunit;

namespace ClinicBooking.Domain.Tests;

public class DomainRulesTests
{
    [Fact]
    public void AddressValidatesRequiredFieldsAndComparesValues()
    {
        Assert.True(Address.Create(" ", null, "12345", "Stad", "SE").IsFailure);
        Assert.True(Address.Create("Gata 1", null, "", "Stad", "SE").IsFailure);

        var first = Address.Create(" Gata 1 ", " ", " 12345 ", " Stad ", " SE ").Value;
        var second = Address.Create("Gata 1", null, "12345", "Stad", "SE").Value;
        Assert.NotNull(first);
        Assert.Equal(first, second);
        Assert.Equal(first.GetHashCode(), second!.GetHashCode());
    }

    [Theory]
    [InlineData("199001010017", true)]
    [InlineData("199001610014", true)]
    [InlineData("199001010018", false)]
    [InlineData("199002300011", false)]
    [InlineData("19900101-0017", false)]
    [InlineData("abcdefghijk1", false)]
    [InlineData(null, false)]
    public void ValidatesPersonalNumbers(string? input, bool expected)
    {
        Assert.Equal(expected, PersonNumber.Create(input).IsSuccess);
    }

    [Fact]
    public void SignedEntryRejectsChangesAndResigning()
    {
        var now = DateTimeOffset.UtcNow;
        var entry = JournalEntry.Create(Guid.NewGuid(), null, "raw", "draft", "sv", "test", "1", now, "clinician").Value!;
        Assert.True(entry.Edit("reviewed", "clinician", now).IsSuccess);
        Assert.True(entry.Sign("clinician", now).IsSuccess);

        Assert.True(entry.Edit("changed", "clinician", now).IsFailure);
        Assert.True(entry.Sign("other", now).IsFailure);
        Assert.True(entry.SoftDelete("clinician", now).IsFailure);
        Assert.Equal("reviewed", entry.EditedText);
        Assert.Equal("clinician", entry.SignedBy);
        Assert.Equal("raw", entry.RawText);
    }

    [Fact]
    public void EmptyDraftAndNonUtcTimeCannotBeSigned()
    {
        var now = DateTimeOffset.UtcNow;
        var entry = JournalEntry.Create(Guid.NewGuid(), null, "", "", "sv", "test", "1", now, "clinician").Value!;
        Assert.True(entry.Sign("clinician", now).IsFailure);
        Assert.True(entry.Edit("reviewed", "clinician", now).IsSuccess);
        Assert.True(entry.Sign("clinician", now.ToOffset(TimeSpan.FromHours(1))).IsFailure);
        Assert.False(entry.IsSigned);
    }

    [Fact]
    public void DeletedDraftCannotBeEditedOrSigned()
    {
        var now = DateTimeOffset.UtcNow;
        var entry = JournalEntry.Create(Guid.NewGuid(), null, "raw", "draft", "sv", "test", "1",
            now, "clinician").Value!;

        Assert.True(entry.SoftDelete("clinician", now).IsSuccess);
        Assert.True(entry.Edit("updated", "clinician", now).IsFailure);
        Assert.True(entry.Sign("clinician", now).IsFailure);
        Assert.Equal("draft", entry.EditedText);
    }

    [Fact]
    public void AddendumRequiresSignedEntryAndPreservesOriginal()
    {
        var now = DateTimeOffset.UtcNow;
        var entry = JournalEntry.Create(Guid.NewGuid(), null, "raw", "original", "sv", "test", "1", now, "clinician").Value!;
        Assert.True(entry.AddCorrection("correction", "clinician", now).IsFailure);
        Assert.True(entry.Sign("clinician", now).IsSuccess);
        Assert.True(entry.AddCorrection("correction", "clinician", now.AddSeconds(-1)).IsFailure);

        var correction = entry.AddCorrection("correction", "clinician", now.AddSeconds(1)).Value!;
        Assert.Equal(entry.Id, correction.JournalEntryId);
        Assert.Equal(entry.PatientId, correction.PatientId);
        Assert.Equal("original", entry.EditedText);
        Assert.Equal("correction", correction.Text);
    }

    [Fact]
    public void DiagnosisReplacementPreservesOriginalAndCannotCrossPatients()
    {
        var patientId = Guid.NewGuid();
        var now = DateTimeOffset.UtcNow;
        var original = CreateDiagnosis(patientId, "A00", now);
        var otherPatient = CreateDiagnosis(Guid.NewGuid(), "B00", now.AddMinutes(1));
        var replacement = CreateDiagnosis(patientId, "B00", now.AddMinutes(1));

        Assert.True(original.ReplaceWith(otherPatient).IsFailure);
        Assert.Null(original.ReplacedById);
        Assert.True(original.ReplaceWith(replacement).IsSuccess);
        Assert.Equal(replacement.Id, original.ReplacedById);
        Assert.Equal("A00", original.Icd10Code);
        Assert.Equal("B00", replacement.Icd10Code);
        Assert.True(original.ReplaceWith(replacement).IsFailure);
    }

    [Fact]
    public void DiagnosisRejectsInvalidMetadataAndDateRange()
    {
        var result = Diagnosis.Create(Guid.NewGuid(), null, "A00", "test", null,
            DiagnosisStatus.Active, new DateOnly(2024, 2, 1), new DateOnly(2024, 1, 1),
            "clinician", null, DateTimeOffset.UtcNow, "clinician");
        Assert.True(result.IsFailure);
        Assert.True(Diagnosis.Create(Guid.Empty, null, "A00", "test", null, DiagnosisStatus.Active,
            null, null, "clinician", null, DateTimeOffset.UtcNow, "clinician").IsFailure);
    }

    [Fact]
    public void MedicationReplacementKeepsOriginalDose()
    {
        var patientId = Guid.NewGuid();
        var now = DateTimeOffset.UtcNow;
        var original = CreateMedication(patientId, "1", now);
        var replacement = CreateMedication(patientId, "2", now.AddMinutes(1));

        Assert.True(original.ReplaceWith(replacement).IsSuccess);
        Assert.Equal("1", original.Dose);
        Assert.Equal("2", replacement.Dose);
        Assert.Equal(replacement.Id, original.ReplacedById);
    }

    [Fact]
    public void SoftDeletedRecordKeepsItsContentAndCannotBeReplaced()
    {
        var patientId = Guid.NewGuid();
        var now = DateTimeOffset.UtcNow;
        var original = CreateDiagnosis(patientId, "A00", now);
        var replacement = CreateDiagnosis(patientId, "B00", now.AddMinutes(2));

        Assert.True(original.SoftDelete("clinician", now.AddSeconds(-1)).IsFailure);
        Assert.False(original.IsDeleted);
        Assert.True(original.SoftDelete("clinician", now.AddMinutes(1)).IsSuccess);
        Assert.True(original.IsDeleted);
        Assert.Equal("A00", original.Icd10Code);
        Assert.True(original.ReplaceWith(replacement).IsFailure);
        Assert.True(original.SoftDelete("clinician", now.AddMinutes(2)).IsFailure);
    }

    private static Diagnosis CreateDiagnosis(Guid patientId, string code, DateTimeOffset createdAt) =>
        Diagnosis.Create(patientId, null, code, "test", null, DiagnosisStatus.Active, null, null,
            "clinician", null, createdAt, "clinician").Value!;

    private static Medication CreateMedication(Guid patientId, string dose, DateTimeOffset createdAt) =>
        Medication.Create(patientId, null, "A01", "test", "test", "10 mg", "tablet", dose, "daily", "oral",
            new DateOnly(2024, 1, 1), null, null, "clinician", MedicationStatus.Active, null, null,
            createdAt, "clinician").Value!;
}
