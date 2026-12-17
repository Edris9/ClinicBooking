namespace ClinicBooking.SharedKernel;

/// <summary>Describes a recoverable application error.</summary>
public sealed record Error(string Code, string Message);

/// <summary>Represents success or failure without throwing for expected errors.</summary>
public class Result
{
    private Result(bool isSuccess, Error? error)
    {
        IsSuccess = isSuccess;
        Error = error;
    }

    /// <summary>Gets whether the operation succeeded.</summary>
    public bool IsSuccess { get; }
    /// <summary>Gets whether the operation failed.</summary>
    public bool IsFailure => !IsSuccess;
    /// <summary>Gets the application error for a failed operation.</summary>
    public Error? Error { get; }

    /// <summary>Creates a successful result.</summary>
    public static Result Success() => new(true, null);
    /// <summary>Creates a failed result.</summary>
    public static Result Failure(Error error) => new(false, error);
}

/// <summary>Represents a value result or a recoverable application error.</summary>
public sealed class Result<T>
{
    private Result(bool isSuccess, T? value, Error? error)
    {
        IsSuccess = isSuccess;
        Value = value;
        Error = error;
    }

    /// <summary>Gets whether the operation succeeded.</summary>
    public bool IsSuccess { get; }
    /// <summary>Gets whether the operation failed.</summary>
    public bool IsFailure => !IsSuccess;
    /// <summary>Gets the value for a successful operation.</summary>
    public T? Value { get; }
    /// <summary>Gets the application error for a failed operation.</summary>
    public Error? Error { get; }

    /// <summary>Creates a successful value result.</summary>
    public static Result<T> Success(T value) => new(true, value, null);
    /// <summary>Creates a failed value result.</summary>
    public static Result<T> Failure(Error error) => new(false, default, error);
}
