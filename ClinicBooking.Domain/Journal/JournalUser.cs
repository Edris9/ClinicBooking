namespace ClinicBooking.Domain.Journal;

public static class JournalUserRoles
{
    public const string Practitioner = "Behandlare";
    public const string Admin = "Admin";
}

/// <summary>Clinic user metadata for the journal database. Authentication is intentionally separate.</summary>
public sealed class JournalUser
{
    private JournalUser()
    {
        Username = string.Empty;
        FullName = string.Empty;
        Role = string.Empty;
        Profession = string.Empty;
    }

    private JournalUser(Guid id, string username, string fullName, string role, string profession,
        Guid clinicId, bool isActive)
    {
        Id = id;
        Username = username;
        FullName = fullName;
        Role = role;
        Profession = profession;
        ClinicId = clinicId;
        IsActive = isActive;
    }

    public Guid Id { get; private set; }
    public string Username { get; private set; }
    public string FullName { get; private set; }
    public string Role { get; private set; }
    public string Profession { get; private set; }
    public Guid ClinicId { get; private set; }
    public bool IsActive { get; private set; }

    public static JournalUser Create(Guid id, string username, string fullName, string role,
        string profession, Guid clinicId, bool isActive)
    {
        if (id == Guid.Empty || clinicId == Guid.Empty || string.IsNullOrWhiteSpace(username) ||
            string.IsNullOrWhiteSpace(fullName) ||
            role is not JournalUserRoles.Practitioner and not JournalUserRoles.Admin)
        {
            throw new ArgumentException("The journal user is invalid.");
        }

        return new JournalUser(id, username.Trim(), fullName.Trim(), role, profession.Trim(), clinicId, isActive);
    }
}
