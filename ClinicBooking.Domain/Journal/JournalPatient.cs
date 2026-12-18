using System.Globalization;
using ClinicBooking.SharedKernel;

namespace ClinicBooking.Domain.Journal;

/// <summary>Identity record for a journal patient, independent of the booking patient.</summary>
public sealed class JournalPatient : Entity<Guid>
{
    private readonly List<NextOfKin> _nextOfKin = [];
    private readonly List<PatientRepresentative> _representatives = [];
    private readonly List<PatientFlag> _flags = [];
    private byte[] _rowVersion = [];

    private JournalPatient(Guid id, PatientIdentifier identifier, string firstName, string lastName,
        DateOnly birthDate, Guid clinicId, bool isActive, DateTimeOffset createdAt, string createdBy)
    {
        Id = id;
        Identifier = identifier;
        FirstName = firstName;
        LastName = lastName;
        BirthDate = birthDate;
        ClinicId = clinicId;
        IsActive = isActive;
        CreatedAt = createdAt;
        CreatedBy = createdBy;
    }

    public PatientIdentifier Identifier { get; }
    public string FirstName { get; private set; }
    public string LastName { get; private set; }
    public DateOnly BirthDate { get; private set; }
    public Guid ClinicId { get; }
    public int? BookingPatientId { get; private set; }
    public bool IsActive { get; private set; }
    public DateTimeOffset CreatedAt { get; }
    public string CreatedBy { get; }
    public DateTimeOffset? ModifiedAt { get; private set; }
    public string? ModifiedBy { get; private set; }
    public bool IsDeleted { get; private set; }
    /// <summary>Indicates that the identifier belongs to synthetic test data.</summary>
    public bool IsTestIdentity { get; private set; }
    /// <summary>Database-generated concurrency token; returned as a defensive copy.</summary>
    public byte[] RowVersion => (byte[])_rowVersion.Clone();
    public PatientContact? Contact { get; private set; }
    public PatientDemographics? Demographics { get; private set; }
    public PatientCareRelationship? CareRelationship { get; private set; }
    public PatientConsent? Consent { get; private set; }
    public PatientCoverage? Coverage { get; private set; }
    public IReadOnlyList<NextOfKin> NextOfKin => _nextOfKin.AsReadOnly();
    public IReadOnlyList<PatientRepresentative> Representatives => _representatives.AsReadOnly();
    public IReadOnlyList<PatientFlag> Flags => _flags.AsReadOnly();

    public Result LinkBookingPatient(int bookingPatientId)
    {
        if (bookingPatientId <= 0)
        {
            return Result.Failure(new Error(
                "Patient.InvalidBookingPatient",
                "Bokningspatientens ID är ogiltigt."));
        }

        BookingPatientId = bookingPatientId;
        return Result.Success();
    }

    public Result UpdateBookingDetails(
        string? firstName,
        string? lastName,
        DateOnly birthDate,
        PatientContact? contact,
        PatientCareRelationship? careRelationship,
        string? userId,
        DateTimeOffset changedAt)
    {
        var validation = ValidateChange(userId, changedAt);
        if (validation.IsFailure)
            return validation;
        if (string.IsNullOrWhiteSpace(firstName) ||
            string.IsNullOrWhiteSpace(lastName) ||
            birthDate == default ||
            contact is null ||
            careRelationship is null)
        {
            return Result.Failure(new Error(
                "Patient.Invalid",
                "Patientuppgifterna är ogiltiga."));
        }

        FirstName = firstName.Trim();
        LastName = lastName.Trim();
        BirthDate = birthDate;
        Contact = contact;
        CareRelationship = careRelationship;
        RecordChange(userId!, changedAt);
        return Result.Success();
    }

    /// <summary>Creates a patient with a caller-provided pseudonym and validated identity.</summary>
    public static Result<JournalPatient> Create(Guid id, PatientIdentifier? identifier, string? firstName,
        string? lastName, DateOnly birthDate, DateTimeOffset createdAt, string? createdBy,
        bool isTestIdentity = false)
        => Create(id, identifier, firstName, lastName, birthDate, Guid.Empty, true, createdAt, createdBy,
            isTestIdentity);

    /// <summary>Creates an imported patient while preserving clinic membership and active state.</summary>
    public static Result<JournalPatient> Create(Guid id, PatientIdentifier? identifier, string? firstName,
        string? lastName, DateOnly birthDate, Guid clinicId, bool isActive, DateTimeOffset createdAt,
        string? createdBy, bool isTestIdentity = false)
    {
        if (id == Guid.Empty || identifier is null || string.IsNullOrWhiteSpace(firstName) ||
            string.IsNullOrWhiteSpace(lastName) || birthDate == default ||
            createdAt == default || createdAt.Offset != TimeSpan.Zero || string.IsNullOrWhiteSpace(createdBy))
        {
            return Invalid();
        }

        if (identifier is PersonNumber personNumber)
        {
            var value = personNumber.Value;
            var year = int.Parse(value.AsSpan(0, 4), CultureInfo.InvariantCulture);
            var month = int.Parse(value.AsSpan(4, 2), CultureInfo.InvariantCulture);
            var day = int.Parse(value.AsSpan(6, 2), CultureInfo.InvariantCulture);
            if (day > 60)
            {
                day -= 60;
            }

            if (birthDate != new DateOnly(year, month, day))
            {
                return Invalid();
            }
        }

        var patient = new JournalPatient(id, identifier, firstName.Trim(),
            lastName.Trim(), birthDate, clinicId, isActive, createdAt, createdBy.Trim())
        {
            IsTestIdentity = isTestIdentity
        };
        return Result<JournalPatient>.Success(patient);
    }

    /// <summary>Replaces contact details on an active patient and records the change.</summary>
    public Result UpdateContact(PatientContact? contact, string? userId, DateTimeOffset changedAt)
    {
        var validation = ValidateChange(userId, changedAt);
        if (validation.IsFailure)
        {
            return validation;
        }

        if (contact is null)
        {
            return Result.Failure(new Error("Patient.InvalidContact", "Kontaktuppgifter saknas."));
        }

        Contact = contact;
        RecordChange(userId!, changedAt);
        return Result.Success();
    }

    /// <summary>Updates patient demographics and validates interpreter and death-date information.</summary>
    public Result UpdateDemographics(PatientDemographics? details, string? userId, DateTimeOffset changedAt)
    {
        var validation = ValidateChange(userId, changedAt);
        if (validation.IsFailure)
        {
            return validation;
        }

        if (details is null || !Enum.IsDefined(details.LegalSex) ||
            (details.InterpreterRequired && string.IsNullOrWhiteSpace(details.InterpreterLanguage)) ||
            (details.DeceasedOn.HasValue && details.DeceasedOn.Value < BirthDate))
        {
            return Result.Failure(new Error("Patient.InvalidDemographics", "Patientuppgifterna är ogiltiga."));
        }

        Demographics = details;
        RecordChange(userId!, changedAt);
        return Result.Success();
    }

    /// <summary>Adds a relative or contact person.</summary>
    public Result AddNextOfKin(NextOfKin? person, string? userId, DateTimeOffset changedAt)
    {
        var validation = ValidateChange(userId, changedAt);
        if (validation.IsFailure)
        {
            return validation;
        }

        if (person is null || string.IsNullOrWhiteSpace(person.Name) || string.IsNullOrWhiteSpace(person.Relationship))
        {
            return Result.Failure(new Error("Patient.InvalidNextOfKin", "Närstående är ogiltig."));
        }

        _nextOfKin.Add(person);
        RecordChange(userId!, changedAt);
        return Result.Success();
    }

    /// <summary>Adds a patient representative for a valid period.</summary>
    public Result AddRepresentative(PatientRepresentative? representative, string? userId, DateTimeOffset changedAt)
    {
        var validation = ValidateChange(userId, changedAt);
        if (validation.IsFailure)
        {
            return validation;
        }

        if (representative is null || string.IsNullOrWhiteSpace(representative.Name) ||
            !Enum.IsDefined(representative.Type) || !ValidPeriod(representative.ValidFrom, representative.ValidTo))
        {
            return Result.Failure(new Error("Patient.InvalidRepresentative", "Ställföreträdaren är ogiltig."));
        }

        _representatives.Add(representative);
        RecordChange(userId!, changedAt);
        return Result.Success();
    }

    /// <summary>Adds a patient flag for a valid period.</summary>
    public Result AddFlag(PatientFlag? flag, string? userId, DateTimeOffset changedAt)
    {
        var validation = ValidateChange(userId, changedAt);
        if (validation.IsFailure)
        {
            return validation;
        }

        if (flag is null || flag.Id == Guid.Empty || !Enum.IsDefined(flag.Type) ||
            string.IsNullOrWhiteSpace(flag.Description) || !ValidPeriod(flag.ValidFrom, flag.ValidTo) ||
            _flags.Any(existing => existing.Id == flag.Id))
        {
            return Result.Failure(new Error("Patient.InvalidFlag", "Patientflaggan är ogiltig."));
        }

        _flags.Add(flag);
        RecordChange(userId!, changedAt);
        return Result.Success();
    }

    /// <summary>Updates the patient's care relationship.</summary>
    public Result UpdateCareRelationship(PatientCareRelationship? relationship, string? userId, DateTimeOffset changedAt)
    {
        var validation = ValidateChange(userId, changedAt);
        if (validation.IsFailure)
        {
            return validation;
        }

        if (relationship is null)
        {
            return Result.Failure(new Error("Patient.InvalidCareRelationship", "Vårdrelationen saknas."));
        }

        CareRelationship = relationship;
        RecordChange(userId!, changedAt);
        return Result.Success();
    }

    /// <summary>Updates a patient's consent information.</summary>
    public Result UpdateConsent(PatientConsent? consent, string? userId, DateTimeOffset changedAt)
    {
        var validation = ValidateChange(userId, changedAt);
        if (validation.IsFailure)
        {
            return validation;
        }

        if (consent is null || consent.RecordedOn == default)
        {
            return Result.Failure(new Error("Patient.InvalidConsent", "Samtycket är ogiltigt."));
        }

        Consent = consent;
        RecordChange(userId!, changedAt);
        return Result.Success();
    }

    /// <summary>Updates insurance and high-cost protection information.</summary>
    public Result UpdateCoverage(PatientCoverage? coverage, string? userId, DateTimeOffset changedAt)
    {
        var validation = ValidateChange(userId, changedAt);
        if (validation.IsFailure)
        {
            return validation;
        }

        if (coverage is null)
        {
            return Result.Failure(new Error("Patient.InvalidCoverage", "Försäkringsuppgifterna saknas."));
        }

        Coverage = coverage;
        RecordChange(userId!, changedAt);
        return Result.Success();
    }

    /// <summary>Soft-deletes an identity record without removing it.</summary>
    public Result SoftDelete(string? userId, DateTimeOffset deletedAt)
    {
        var validation = ValidateChange(userId, deletedAt);
        if (validation.IsFailure)
        {
            return validation;
        }

        IsDeleted = true;
        RecordChange(userId!, deletedAt);
        return Result.Success();
    }

    private void RecordChange(string userId, DateTimeOffset changedAt)
    {
        ModifiedAt = changedAt;
        ModifiedBy = userId.Trim();
    }

    private static bool ValidPeriod(DateOnly from, DateOnly? to) =>
        from != default && (!to.HasValue || to.Value >= from);

    private Result ValidateChange(string? userId, DateTimeOffset changedAt)
    {
        if (IsDeleted)
        {
            return Result.Failure(new Error("Patient.Deleted", "Patienten är borttagen."));
        }

        if (string.IsNullOrWhiteSpace(userId) || changedAt.Offset != TimeSpan.Zero ||
            changedAt < (ModifiedAt ?? CreatedAt))
        {
            return Result.Failure(new Error("Patient.InvalidChange", "Ändringen är ogiltig."));
        }

        return Result.Success();
    }

    private static Result<JournalPatient> Invalid() =>
        Result<JournalPatient>.Failure(new Error("Patient.Invalid", "Patientuppgifterna är ogiltiga."));
}
