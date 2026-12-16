using ClinicBooking.SharedKernel;
using MediatR;

namespace ClinicBooking.Application.Journal.Common;

public enum JournalDatabase
{
    Patient,
    Clinic
}

public interface IJournalRequest;

public interface IJournalRequest<TResponse> : IJournalRequest, IRequest<Result<TResponse>>;

public interface IJournalCommand
{
    JournalDatabase Database { get; }
}

public interface IJournalCommand<TResponse> : IJournalCommand, IJournalRequest<TResponse>;

public interface IPatientAccessRequest
{
    IReadOnlyList<Guid> GetPatientIds(object? response);
}

[AttributeUsage(AttributeTargets.Class, AllowMultiple = false, Inherited = true)]
public sealed class RequiresRoleAttribute(params string[] roles) : Attribute
{
    public IReadOnlyList<string> Roles { get; } = roles;
}

public static class JournalRoles
{
    public const string Practitioner = "Behandlare";
    public const string Admin = "Admin";
}

