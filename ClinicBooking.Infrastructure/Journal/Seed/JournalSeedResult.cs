namespace ClinicBooking.Infrastructure.Journal.Seed;

public sealed record SeedOrphan(string Table, string RowId, string MissingReference);

public sealed record SeedAdjustment(string Reason, int RowCount);

public sealed class JournalSeedResult
{
    private readonly Dictionary<string, int> _sourceCounts = new(StringComparer.Ordinal);
    private readonly Dictionary<string, int> _databaseCounts = new(StringComparer.Ordinal);
    private readonly List<SeedOrphan> _orphans = [];
    private readonly List<SeedAdjustment> _adjustments = [];
    private readonly List<string> _discrepancies = [];

    public IReadOnlyDictionary<string, int> SourceCounts => _sourceCounts;
    public IReadOnlyDictionary<string, int> DatabaseCounts => _databaseCounts;
    public IReadOnlyList<SeedOrphan> Orphans => _orphans;
    public IReadOnlyList<SeedAdjustment> Adjustments => _adjustments;
    public IReadOnlyList<string> Discrepancies => _discrepancies;

    internal void SetSourceCount(string table, int count) => _sourceCounts[table] = count;
    internal void SetDatabaseCount(string table, int count) => _databaseCounts[table] = count;
    internal void AddOrphan(string table, string rowId, string missingReference) =>
        _orphans.Add(new SeedOrphan(table, rowId, missingReference));
    internal void AddAdjustment(string reason, int rowCount) =>
        _adjustments.Add(new SeedAdjustment(reason, rowCount));
    internal void AddDiscrepancy(string discrepancy) => _discrepancies.Add(discrepancy);
}
