using System.Text.RegularExpressions;
using ClinicBooking.Application.Journal.Common;
using ClinicBooking.Domain.Journal;

namespace ClinicBooking.Application.Journal.Proposals;

public sealed partial class PlaceholderResolver(
    IRepository<Diagnosis> diagnoses,
    IRepository<Medication> medications)
    : IPlaceholderResolver
{
    public async Task<string> ResolveAsync(Guid patientId, string text,
        CancellationToken cancellationToken)
    {
        var diagnosisItems = await diagnoses.GetByPatientIdAsync(patientId, cancellationToken);
        var medicationItems = await medications.GetByPatientIdAsync(patientId, cancellationToken);
        return PlaceholderRegex().Replace(text, match =>
        {
            var kind = match.Groups["kind"].Value;
            var code = match.Groups["code"].Value;
            return kind switch
            {
                "diagnos" => diagnosisItems.FirstOrDefault(
                    item => string.Equals(item.Icd10Code, code, StringComparison.OrdinalIgnoreCase))?.Description
                    ?? code,
                "medicin" => medicationItems.FirstOrDefault(
                    item => string.Equals(item.AtcCode, code, StringComparison.OrdinalIgnoreCase))?.DrugName
                    ?? code,
                _ => match.Value
            };
        });
    }

    [GeneratedRegex(@"\{\{(?<kind>diagnos|medicin):(?<code>[^}]+)\}\}", RegexOptions.IgnoreCase)]
    private static partial Regex PlaceholderRegex();
}

