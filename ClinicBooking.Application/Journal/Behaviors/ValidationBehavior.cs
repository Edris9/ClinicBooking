using ClinicBooking.Application.Journal.Common;
using ClinicBooking.SharedKernel;
using FluentValidation;
using MediatR;

namespace ClinicBooking.Application.Journal.Behaviors;

public sealed class JournalValidationBehavior<TRequest, TMessageResult>(
    IEnumerable<IValidator<TRequest>> validators)
    : IPipelineBehavior<TRequest, TMessageResult>
    where TRequest : IJournalRequest
{
    public async Task<TMessageResult> Handle(
        TRequest request, RequestHandlerDelegate<TMessageResult> next,
        CancellationToken cancellationToken)
    {
        if (!validators.Any())
        {
            return await next();
        }

        var context = new ValidationContext<TRequest>(request);
        var failures = (await Task.WhenAll(
                validators.Select(validator => validator.ValidateAsync(context, cancellationToken))))
            .SelectMany(result => result.Errors)
            .Where(failure => failure is not null)
            .ToList();

        if (failures.Count == 0)
        {
            return await next();
        }

        return JournalResults.Failure<TMessageResult>(JournalErrors.Validation(
            string.Join("; ", failures.Select(failure => failure.ErrorMessage))));
    }
}

