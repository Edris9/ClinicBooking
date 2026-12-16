using ClinicBooking.Application.Journal.Common;
using MediatR;
using Microsoft.Extensions.Logging;

namespace ClinicBooking.Application.Journal.Behaviors;

public sealed class LoggingBehavior<TRequest, TMessageResult>(
    ILogger<LoggingBehavior<TRequest, TMessageResult>> logger)
    : IPipelineBehavior<TRequest, TMessageResult>
    where TRequest : IJournalRequest
{
    public async Task<TMessageResult> Handle(
        TRequest request, RequestHandlerDelegate<TMessageResult> next,
        CancellationToken cancellationToken)
    {
        logger.LogDebug("Handling journal request {Request}", typeof(TRequest).Name);
        var response = await next();
        logger.LogDebug("Handled journal request {Request}; success={Success}",
            typeof(TRequest).Name, JournalResults.IsSuccess(response));
        return response;
    }
}

