using System.Reflection;
using ClinicBooking.Application.Journal.Common;
using ClinicBooking.SharedKernel;
using MediatR;

namespace ClinicBooking.Application.Journal.Behaviors;

public sealed class AuthorizationBehavior<TRequest, TMessageResult>(IJournalUserContext user)
    : IPipelineBehavior<TRequest, TMessageResult>
    where TRequest : IJournalRequest
{
    public async Task<TMessageResult> Handle(
        TRequest request, RequestHandlerDelegate<TMessageResult> next,
        CancellationToken cancellationToken)
    {
        var required = typeof(TRequest).GetCustomAttribute<RequiresRoleAttribute>();
        if (required is null || required.Roles.Count == 0)
        {
            return await next();
        }

        if (!user.IsAuthenticated || string.IsNullOrWhiteSpace(user.UserId))
        {
            return JournalResults.Failure<TMessageResult>(JournalErrors.Unauthenticated);
        }

        return required.Roles.Any(role => user.Roles.Contains(role))
            ? await next()
            : JournalResults.Failure<TMessageResult>(JournalErrors.Forbidden);
    }
}

