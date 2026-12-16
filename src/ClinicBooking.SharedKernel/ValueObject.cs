namespace ClinicBooking.SharedKernel;

/// <summary>Base type for immutable value objects.</summary>
public abstract class ValueObject
{
    /// <summary>Gets values that participate in equality.</summary>
    protected abstract IEnumerable<object?> GetEqualityComponents();

    /// <inheritdoc />
    public override bool Equals(object? obj)
    {
        if (obj is not ValueObject other || GetType() != other.GetType())
        {
            return false;
        }

        return GetEqualityComponents().SequenceEqual(other.GetEqualityComponents());
    }

    /// <inheritdoc />
    public override int GetHashCode()
    {
        return GetEqualityComponents()
            .Aggregate(0, (hash, value) => HashCode.Combine(hash, value));
    }
}
