using ClinicBooking.Domain.Journal;
using ClinicBooking.Application.Journal.Common;
using ClinicBooking.SharedKernel;

namespace ClinicBooking.Web.Features.Journal;

public static class JournalFieldNames
{
    public const string Type = "Type";
    public const string Reason = "Reason";
    public const string UserId = "UserId";
    public const string Start = "Start";
    public const string Code = "Code";
    public const string Description = "Description";
    public const string Status = "Status";
    public const string OnsetDate = "OnsetDate";
    public const string EndDate = "EndDate";
    public const string Notes = "Notes";
    public const string VisitId = "VisitId";
    public const string AtcCode = "AtcCode";
    public const string Substance = "Substance";
    public const string DrugName = "DrugName";
    public const string Strength = "Strength";
    public const string Form = "Form";
    public const string Dose = "Dose";
    public const string Frequency = "Frequency";
    public const string Route = "Route";
    public const string StartDate = "StartDate";
    public const string DiagnosisId = "DiagnosisId";
    public const string Reaction = "Reaction";
    public const string Severity = "Severity";
    public const string NotedDate = "NotedDate";
    public const string Value = "Value";
    public const string Unit = "Unit";
    public const string MeasuredAt = "MeasuredAt";
    public const string RawText = "RawText";
    public const string EditedText = "EditedText";
    public const string Language = "Language";
    public const string Model = "Model";
    public const string ModelVersion = "ModelVersion";
    public const string Vaccine = "Vaccine";
    public const string AdministeredBy = "AdministeredBy";
    public const string AdministeredAt = "AdministeredAt";
    public const string PerformedBy = "PerformedBy";
    public const string PerformedAt = "PerformedAt";
    public const string Recipient = "Recipient";
    public const string IssuedAt = "IssuedAt";
    public const string Title = "Title";
    public const string ContentType = "ContentType";
    public const string StorageKey = "StorageKey";
}

public sealed record EntityColumn<T>(string Title, Func<T, string?> Value);

public sealed record EntityFormField<T>(
    string Key,
    string Label,
    Func<T, string?>? Value = null,
    string? Default = null,
    bool Required = true);

public interface IEntityDescriptor
{
    string Key { get; }
    string Title { get; }
    string Icon { get; }
    string RequiredRole { get; }
    Type EntityType { get; }
    Type GridComponentType { get; }
}

public sealed class EntityDescriptor<T> : IEntityDescriptor
    where T : Entity<Guid>
{
    public EntityDescriptor(
        string key,
        string title,
        string icon,
        IReadOnlyList<EntityColumn<T>> columns,
        IReadOnlyList<EntityFormField<T>> fields,
        Func<Guid, Guid, IReadOnlyDictionary<string, string>, string, T?>? build)
    {
        Key = key;
        Title = title;
        Icon = icon;
        Columns = columns;
        Fields = fields;
        BuildEntity = build;
        GridComponentType = typeof(JournalEntityGrid<>).MakeGenericType(typeof(T));
    }

    public string Key { get; }
    public string Title { get; }
    public string Icon { get; }
    public string RequiredRole => JournalRoles.Practitioner;
    public Type EntityType => typeof(T);
    public Type GridComponentType { get; }
    public IReadOnlyList<EntityColumn<T>> Columns { get; }
    public IReadOnlyList<EntityFormField<T>> Fields { get; }
    public Func<Guid, Guid, IReadOnlyDictionary<string, string>, string, T?>? BuildEntity { get; }

    public T? Build(Guid patientId, Guid clinicId, IReadOnlyDictionary<string, string> values,
        string userId) =>
        BuildEntity?.Invoke(patientId, clinicId, values, userId);
}

