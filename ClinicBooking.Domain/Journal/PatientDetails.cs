namespace ClinicBooking.Domain.Journal;

public enum LegalSex
{
    Unknown,
    Female,
    Male
}

public enum RepresentativeType
{
    Guardian,
    LegalRepresentative,
    Proxy
}

public enum PatientFlagType
{
    Infection,
    ViolenceRisk,
    SuicideRisk,
    DrugHypersensitivity,
    InterpreterRequired,
    FallRisk
}

/// <summary>Demographic details of a journal patient.</summary>
public sealed record PatientDemographics(
    string? PreferredName,
    string? MiddleName,
    LegalSex LegalSex,
    string? GenderIdentity,
    string? MaritalStatus,
    string? Nationality,
    string? NativeLanguage,
    bool InterpreterRequired,
    string? InterpreterLanguage,
    DateOnly? DeceasedOn,
    bool ProtectedIdentity,
    bool HasRestriction);

/// <summary>A patient's relative or other contact person.</summary>
public sealed record NextOfKin(
    string Name,
    string Relationship,
    string? Phone,
    string? Email,
    bool MayReceiveInformation,
    bool IsRepresentative,
    bool IsEmergencyContact);

/// <summary>A person authorized to represent a patient.</summary>
public sealed record PatientRepresentative(
    string Name,
    RepresentativeType Type,
    string? Phone,
    DateOnly ValidFrom,
    DateOnly? ValidTo);

/// <summary>Care providers associated with a patient.</summary>
public sealed record PatientCareRelationship(
    string? HealthCentre,
    string? CareContact,
    string? ResponsiblePhysician,
    string? Referrer);

/// <summary>Patient consent and restrictions on shared records.</summary>
public sealed record PatientConsent(
    bool SharedRecordConsent,
    bool NationalOverviewRestricted,
    DateOnly RecordedOn);

/// <summary>Insurance and high-cost protection information.</summary>
public sealed record PatientCoverage(DateOnly? HighCostProtectionUntil, string? Insurer);

/// <summary>A time-bounded patient flag.</summary>
public sealed record PatientFlag(Guid Id, PatientFlagType Type, string Description, DateOnly ValidFrom, DateOnly? ValidTo);
