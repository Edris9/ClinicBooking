using System.Reflection;
using ClinicBooking.SharedKernel;

namespace ClinicBooking.Application.Journal.Common;

internal static class JournalResults
{
    public static TResponse Failure<TResponse>(Error error)
    {
        var responseType = typeof(TResponse);
        var factory = responseType.GetMethod("Failure",
            BindingFlags.Public | BindingFlags.Static, [typeof(Error)])
            ?? throw new InvalidOperationException("Journal responses must be Result<T>.");
        return (TResponse)factory.Invoke(null, [error])!;
    }

    public static bool IsSuccess(object? response) =>
        response?.GetType().GetProperty(nameof(Result<object>.IsSuccess))?.GetValue(response) as bool? == true;

    public static Error? Error(object? response) =>
        response?.GetType().GetProperty(nameof(Result<object>.Error))?.GetValue(response) as Error;

    public static object? Value(object? response) =>
        response?.GetType().GetProperty(nameof(Result<object>.Value))?.GetValue(response);
}

