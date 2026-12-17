namespace ClinicBooking.SharedKernel;

/// <summary>Provides common argument guard clauses.</summary>
public static class Guard
{
    /// <summary>Returns a non-empty string or throws for an invalid argument.</summary>
    public static string AgainstNullOrWhiteSpace(string? value, string parameterName)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new ArgumentException("A value is required.", parameterName);
        }

        return value;
    }
}
