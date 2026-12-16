using ClinicBooking.Application.Journal.Common;
using ClinicBooking.SharedKernel;
using MediatR;

namespace ClinicBooking.Application.Journal.Behaviors;

public sealed class TransactionBehavior<TRequest, TMessageResult>(IJournalUnitOfWork unitOfWork)
    : IPipelineBehavior<TRequest, TMessageResult>
    where TRequest : IJournalRequest
{
    public Task<TMessageResult> Handle(
        TRequest request, RequestHandlerDelegate<TMessageResult> next,
        CancellationToken cancellationToken) =>
        request is IJournalCommand command
            ? unitOfWork.InTransactionAsync(command.Database, _ => next(), cancellationToken)
            : next();
}

