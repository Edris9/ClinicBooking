namespace ClinicBooking.SharedKernel;

/// <summary>Marks an entity with creation and modification audit data.</summary>
public interface IAuditable
{
    /// <summary>Gets or sets creation time.</summary>
    DateTimeOffset CreatedAt { get; set; }
    /// <summary>Gets or sets creator identity.</summary>
    string CreatedBy { get; set; }
    /// <summary>Gets or sets modification time.</summary>
    DateTimeOffset? ModifiedAt { get; set; }
    /// <summary>Gets or sets modifier identity.</summary>
    string? ModifiedBy { get; set; }
}

/// <summary>Marks an entity as eligible for soft deletion.</summary>
public interface ISoftDeletable
{
    /// <summary>Gets or sets whether the entity is deleted.</summary>
    bool IsDeleted { get; set; }
}

/// <summary>Base type for entities with a strongly typed identifier.</summary>
public abstract class Entity<TId>
    where TId : notnull
{
    /// <summary>Gets the entity identifier.</summary>
    public TId Id { get; protected set; } = default!;
}
