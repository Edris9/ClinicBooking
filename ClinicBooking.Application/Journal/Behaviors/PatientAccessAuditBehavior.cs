using ClinicBooking.Application.Journal.Common;
using ClinicBooking.Domain.Journal;
using ClinicBooking.SharedKernel;
using MediatR;

namespace ClinicBooking.Application.Journal.Behaviors;

public sealed class PatientAccessAuditBehavior<TRequest, TMessageResult>(
    IPatientAccessAuditWriter writer)
    : IPipelineBehavior<TRequest, TMessageResult>
    where TRequest : IJournalRequest
{
    public async Task<TMessageResult> Handle(
        TRequest request, RequestHandlerDelegate<TMessageResult> next,
        CancellationToken cancellationToken)
    {
        TMessageResult response;
        try
        {
            response = await next();
        }
        catch
        {
            await AuditAsync(request as IPatientAccessRequest, null, AuditOutcome.Failed, cancellationToken);
            throw;
        }

        var outcome = JournalResults.IsSuccess(response) ? AuditOutcome.Succeeded :
            JournalResults.Error(response)?.Code == JournalErrors.Forbidden.Code ? AuditOutcome.Denied :
            AuditOutcome.Failed;
        await AuditAsync(request as IPatientAccessRequest, JournalResults.Value(response),
            outcome, cancellationToken);
        return response;
    }

    private async Task AuditAsync(IPatientAccessRequest? request, object? response,
        AuditOutcome outcome, CancellationToken cancellationToken)
    {
        if (request is null)
        {
            return;
        }

        foreach (var patientId in request.GetPatientIds(response).Distinct())
        {
            await writer.WriteAsync(patientId, typeof(TRequest).Name, outcome, cancellationToken);
        }
    }
}

