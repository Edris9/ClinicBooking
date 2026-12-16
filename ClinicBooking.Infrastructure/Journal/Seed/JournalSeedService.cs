using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using ClinicBooking.Application.Journal.Proposals;
using ClinicBooking.Domain.Journal;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Hosting;

namespace ClinicBooking.Infrastructure.Journal.Seed;

/// <summary>Idempotently imports the synthetic journal CSV data.</summary>
public sealed class JournalSeedService(
    PatientDbContext patientDb,
    ClinicDbContext clinicDb,
    ILogger<JournalSeedService> logger,
    IHostEnvironment environment)
{
    private static readonly Guid NamespaceId = new("d6e3d4aa-7a9f-4af2-8f3f-c0ed9a4b7e31");
    private static readonly CultureInfo Culture = CultureInfo.InvariantCulture;
    private static readonly Dictionary<string, int> ExpectedCounts = new()
    {
        ["patients"] = 10,
        ["users"] = 6,
        ["visits"] = 47,
        ["diagnoses"] = 23,
        ["medications"] = 33,
        ["allergies"] = 4,
        ["measurements"] = 59,
        ["dictations"] = 11
    };

    public async Task<JournalSeedResult> SeedAsync(string directory, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(directory);
        if (!environment.IsDevelopment())
        {
            throw new InvalidOperationException("Journal CSV seed is permitted only in Development.");
        }
        var result = new JournalSeedResult();

        var patients = Read(directory, result, "patients", "patients.csv",
            "patient_id", "personnummer", "first_name", "last_name", "birth_date", "sex", "phone",
            "address", "clinic_id", "created_at", "active");
        var users = Read(directory, result, "users", "users.csv",
            "user_id", "username", "full_name", "role", "clinic_id", "active");
        var visits = Read(directory, result, "visits", "visits.csv",
            "visit_id", "patient_id", "user_id", "clinic_id", "visit_date", "visit_type", "reason");
        var diagnoses = Read(directory, result, "diagnoses", "diagnoses.csv",
            "diagnosis_id", "patient_id", "visit_id", "icd10_code", "description", "status",
            "onset_date", "end_date", "diagnosed_by_user_id", "notes");
        var medications = Read(directory, result, "medications", "medications.csv",
            "medication_id", "patient_id", "visit_id", "atc_code", "drug_name", "strength", "form",
            "dose", "frequency", "route", "start_date", "end_date", "prescribed_by_user_id",
            "indication_diagnosis_id", "status", "stop_reason", "replaced_by_id");
        var allergies = Read(directory, result, "allergies", "allergies.csv",
            "allergy_id", "patient_id", "substance", "reaction", "severity", "noted_date", "status");
        var measurements = Read(directory, result, "measurements", "measurements.csv",
            "measurement_id", "patient_id", "visit_id", "type", "value", "unit", "measured_at");
        var dictations = Read(directory, result, "dictations", "dictations.csv",
            "dictation_id", "visit_id", "patient_id", "user_id", "raw_text", "edited_text", "language",
            "created_at", "signed", "signed_at", "signed_by_user_id");

        foreach (var (table, expected) in ExpectedCounts)
        {
            var actual = result.SourceCounts[table];
            if (actual != expected)
            {
                result.AddDiscrepancy($"{table}: expected {expected}, found {actual}.");
            }
        }

        var patientIds = patients.Select(row => ParseId(row["patient_id"])).ToHashSet();
        var userIds = users.Select(row => ParseId(row["user_id"])).ToHashSet();
        var visitIds = visits.Select(row => ParseId(row["visit_id"])).ToHashSet();
        var diagnosisIds = diagnoses.Select(row => ParseId(row["diagnosis_id"])).ToHashSet();
        var medicationIds = medications.Select(row => ParseId(row["medication_id"])).ToHashSet();

        ValidateReferences(result, patientIds, userIds, visitIds, diagnosisIds, medicationIds,
            visits, diagnoses, medications, allergies, measurements, dictations);
        if (result.Orphans.Count != 0)
        {
            throw new InvalidDataException("Journal seed contains unresolved references.");
        }

        await ImportPatientsAsync(patients, result, cancellationToken);
        await ImportUsersAsync(users, result, cancellationToken);
        await ImportVisitsAsync(visits, result, patientIds, userIds, cancellationToken);
        await ImportDiagnosesAsync(diagnoses, result, patientIds, userIds, visitIds, cancellationToken);
        await ImportMedicationsAsync(medications, result, patientIds, userIds, visitIds, diagnosisIds, cancellationToken);
        await ImportAllergiesAsync(allergies, result, patientIds, cancellationToken);
        await ImportMeasurementsAsync(measurements, result, patientIds, visitIds, cancellationToken);
        await ImportDictationsAsync(dictations, result, patientIds, userIds, visitIds, cancellationToken);
        await ImportDraftsAndProposalsAsync(result, cancellationToken);

        result.SetDatabaseCount("patients", await patientDb.Patients.IgnoreQueryFilters().CountAsync(cancellationToken));
        result.SetDatabaseCount("users", await clinicDb.Users.CountAsync(cancellationToken));
        result.SetDatabaseCount("visits", await clinicDb.Visits.CountAsync(cancellationToken));
        result.SetDatabaseCount("diagnoses", await clinicDb.Diagnoses.CountAsync(cancellationToken));
        result.SetDatabaseCount("medications", await clinicDb.Medications.CountAsync(cancellationToken));
        result.SetDatabaseCount("allergies", await clinicDb.Allergies.CountAsync(cancellationToken));
        result.SetDatabaseCount("measurements", await clinicDb.Measurements.CountAsync(cancellationToken));
        result.SetDatabaseCount("dictations", await clinicDb.JournalEntries.CountAsync(cancellationToken));
        result.SetDatabaseCount("draft_dictations", await clinicDb.JournalEntries.CountAsync(
            entry => entry.SignedAt == null, cancellationToken));
        result.SetDatabaseCount("change_proposals", await clinicDb.ChangeProposals.CountAsync(cancellationToken));

        logger.LogInformation(
            "Journal seed complete. Source rows: {@SourceCounts}. Database rows: {@DatabaseCounts}.",
            result.SourceCounts, result.DatabaseCounts);
        foreach (var adjustment in result.Adjustments)
        {
            logger.LogInformation("Journal seed adjustment: {Reason}; rows={RowCount}.",
                adjustment.Reason, adjustment.RowCount);
        }
        foreach (var orphan in result.Orphans)
        {
            logger.LogWarning("Journal seed orphan: table={Table}, reference={MissingReference}.",
                orphan.Table, orphan.MissingReference);
        }
        foreach (var discrepancy in result.Discrepancies)
        {
            logger.LogWarning("Journal seed source discrepancy: {Discrepancy}", discrepancy);
        }

        return result;
    }

    private static IReadOnlyList<Dictionary<string, string>> Read(
        string directory, JournalSeedResult result, string table, string fileName, params string[] columns)
    {
        var rows = CsvSeedReader.Read(directory, fileName, columns);
        result.SetSourceCount(table, rows.Count);
        return rows;
    }

    private async Task ImportPatientsAsync(
        IReadOnlyList<Dictionary<string, string>> rows, JournalSeedResult result,
        CancellationToken cancellationToken)
    {
        var existing = await LoadIdsAsync(patientDb.Patients.IgnoreQueryFilters().Select(p => p.Id),
            cancellationToken);
        var reserveRows = 0;
        foreach (var row in rows)
        {
            var id = ParseId(row["patient_id"]);
            if (existing.Contains(id))
            {
                continue;
            }

            var normalizedIdentifier = row["personnummer"].Replace("-", string.Empty, StringComparison.Ordinal);
            var reserve = ReserveNumber.Create(normalizedIdentifier);
            Ensure(reserve.IsSuccess, "patients", "personnummer");
            PatientIdentifier identifier = reserve.Value!;
            reserveRows++;

            var created = JournalPatient.Create(id, identifier, row["first_name"], row["last_name"],
                ParseDate(row["birth_date"]), ParseId(row["clinic_id"]), ParseBoolean(row["active"]),
                ParseUtcDate(row["created_at"]), "seed-import", true);
            Ensure(created.IsSuccess, "patients", "domain");
            var patient = created.Value!;
            var contact = new PatientContact(null, null, null, row["phone"], null, null, null,
                "Telefon", false, row["address"]);
            var contactResult = patient.UpdateContact(contact, "seed-import", patient.CreatedAt);
            Ensure(contactResult.IsSuccess, "patients", "contact");
            var sex = row["sex"] switch
            {
                "K" => LegalSex.Female,
                "M" => LegalSex.Male,
                _ => throw new InvalidDataException("Unknown legal sex in patients CSV.")
            };
            var demographics = new PatientDemographics(null, null, sex, null, null, null, null,
                false, null, null, false, false);
            Ensure(patient.UpdateDemographics(demographics, "seed-import", patient.CreatedAt).IsSuccess,
                "patients", "demographics");
            patientDb.Patients.Add(patient);
        }

        result.AddAdjustment("Synthetic personal numbers imported as reserve numbers.", reserveRows);
        result.AddAdjustment(
            "CSV addresses preserved as unstructured text because street-level postal codes are absent.", reserveRows);

        await patientDb.SaveChangesAsync(cancellationToken);
    }

    private async Task ImportUsersAsync(
        IReadOnlyList<Dictionary<string, string>> rows, JournalSeedResult result,
        CancellationToken cancellationToken)
    {
        var existing = await LoadIdsAsync(clinicDb.Users.Select(user => user.Id), cancellationToken);
        var mappedRoles = 0;
        foreach (var row in rows)
        {
            var id = ParseId(row["user_id"]);
            if (existing.Contains(id))
            {
                continue;
            }

            var profession = row["role"];
            var role = string.Equals(profession, JournalUserRoles.Admin, StringComparison.OrdinalIgnoreCase)
                ? JournalUserRoles.Admin
                : JournalUserRoles.Practitioner;
            clinicDb.Users.Add(JournalUser.Create(id, row["username"], row["full_name"], role, profession,
                ParseId(row["clinic_id"]), ParseBoolean(row["active"])));
            if (role == JournalUserRoles.Practitioner)
            {
                mappedRoles++;
            }
        }

        result.AddAdjustment("Practitioner profession labels mapped to the Behandlare authorization role.", mappedRoles);
        await clinicDb.SaveChangesAsync(cancellationToken);
    }

    private async Task ImportVisitsAsync(
        IReadOnlyList<Dictionary<string, string>> rows, JournalSeedResult result, HashSet<Guid> patients,
        HashSet<Guid> users, CancellationToken cancellationToken)
    {
        var existing = await LoadIdsAsync(clinicDb.Visits.IgnoreQueryFilters().Select(v => v.Id), cancellationToken);
        var imported = 0;
        foreach (var row in rows)
        {
            var id = ParseId(row["visit_id"]);
            if (existing.Contains(id) || !ValidParents(result, "visits", id,
                    (ParseId(row["patient_id"]), patients, "patient_id"),
                    (ParseId(row["user_id"]), users, "user_id")))
            {
                continue;
            }

            var created = Visit.Create(id, ParseId(row["patient_id"]), ParseId(row["clinic_id"]),
                row["visit_type"], row["reason"], null, row["user_id"], ParseUtcDate(row["visit_date"]),
                null, VisitStatus.Completed,
                ParseUtcDate(row["visit_date"]), row["user_id"]);
            Ensure(created.IsSuccess, "visits", "domain");
            clinicDb.Visits.Add(created.Value!);
            imported++;
        }

        result.AddAdjustment(
            "Historical visits assigned Completed because the CSV has no visit status field.", imported);
        await clinicDb.SaveChangesAsync(cancellationToken);
    }

    private async Task ImportDiagnosesAsync(
        IReadOnlyList<Dictionary<string, string>> rows, JournalSeedResult result, HashSet<Guid> patients,
        HashSet<Guid> users, HashSet<Guid> visits, CancellationToken cancellationToken)
    {
        var existing = await LoadIdsAsync(clinicDb.Diagnoses.IgnoreQueryFilters().Select(d => d.Id), cancellationToken);
        foreach (var row in rows)
        {
            var id = ParseId(row["diagnosis_id"]);
            if (existing.Contains(id) || !ValidParents(result, "diagnoses", id,
                    (ParseId(row["patient_id"]), patients, "patient_id"),
                    (ParseId(row["visit_id"]), visits, "visit_id"),
                    (ParseId(row["diagnosed_by_user_id"]), users, "diagnosed_by_user_id")))
            {
                continue;
            }

            var created = Diagnosis.Create(id, ParseId(row["patient_id"]), ParseId(row["visit_id"]),
                row["icd10_code"], row["description"], null, ParseDiagnosisStatus(row["status"]),
                ParseOptionalDate(row["onset_date"]), ParseOptionalDate(row["end_date"]),
                row["diagnosed_by_user_id"], NullIfEmpty(row["notes"]),
                ParseUtcDate(row["onset_date"]), row["diagnosed_by_user_id"]);
            Ensure(created.IsSuccess, "diagnoses", "domain");
            clinicDb.Diagnoses.Add(created.Value!);
        }

        await clinicDb.SaveChangesAsync(cancellationToken);
    }

    private async Task ImportMedicationsAsync(
        IReadOnlyList<Dictionary<string, string>> rows, JournalSeedResult result, HashSet<Guid> patients,
        HashSet<Guid> users, HashSet<Guid> visits, HashSet<Guid> diagnoses,
        CancellationToken cancellationToken)
    {
        var existing = await LoadIdsAsync(clinicDb.Medications.IgnoreQueryFilters().Select(m => m.Id), cancellationToken);
        var imported = 0;
        foreach (var row in rows)
        {
            var id = ParseId(row["medication_id"]);
            if (existing.Contains(id) || !ValidParents(result, "medications", id,
                    (ParseId(row["patient_id"]), patients, "patient_id"),
                    (ParseId(row["visit_id"]), visits, "visit_id"),
                    (ParseId(row["prescribed_by_user_id"]), users, "prescribed_by_user_id"),
                    (ParseId(row["indication_diagnosis_id"]), diagnoses, "indication_diagnosis_id")))
            {
                continue;
            }

            var substance = row["drug_name"];
            var created = Medication.Create(id, ParseId(row["patient_id"]), ParseId(row["visit_id"]),
                row["atc_code"], substance, row["drug_name"], row["strength"], row["form"], row["dose"],
                row["frequency"], row["route"], ParseDate(row["start_date"]),
                ParseOptionalDate(row["end_date"]), ParseId(row["indication_diagnosis_id"]),
                row["prescribed_by_user_id"], ParseMedicationStatus(row["status"]),
                NullIfEmpty(row["stop_reason"]), null, ParseUtcDate(row["start_date"]),
                row["prescribed_by_user_id"]);
            Ensure(created.IsSuccess, "medications", "domain");
            clinicDb.Medications.Add(created.Value!);
            imported++;
        }

        await clinicDb.SaveChangesAsync(cancellationToken);
        result.AddAdjustment("Medication substance copied from drug_name because the CSV has no substance field.",
            imported);

        var persisted = await clinicDb.Medications.IgnoreQueryFilters().ToDictionaryAsync(m => m.Id, cancellationToken);
        foreach (var row in rows)
        {
            if (string.IsNullOrWhiteSpace(row["replaced_by_id"]))
            {
                continue;
            }

            var currentId = ParseId(row["medication_id"]);
            var replacementId = ParseId(row["replaced_by_id"]);
            if (!persisted.TryGetValue(currentId, out var current) ||
                !persisted.TryGetValue(replacementId, out var replacement) || current.ReplacedById.HasValue ||
                current.IsDeleted || replacement.IsDeleted)
            {
                continue;
            }

            var replacementResult = current.ReplaceWith(replacement);
            Ensure(replacementResult.IsSuccess, "medications", "replacement");
        }

        await clinicDb.SaveChangesAsync(cancellationToken);
    }

    private async Task ImportAllergiesAsync(
        IReadOnlyList<Dictionary<string, string>> rows, JournalSeedResult result, HashSet<Guid> patients,
        CancellationToken cancellationToken)
    {
        var existing = await LoadIdsAsync(clinicDb.Allergies.IgnoreQueryFilters().Select(a => a.Id), cancellationToken);
        var imported = 0;
        foreach (var row in rows)
        {
            var id = ParseId(row["allergy_id"]);
            if (existing.Contains(id) || !ValidParents(result, "allergies", id,
                    (ParseId(row["patient_id"]), patients, "patient_id")))
            {
                continue;
            }

            var status = row["status"] switch
            {
                "aktiv" => AllergyStatus.Active,
                _ => throw new InvalidDataException("Unknown allergy status in seed data.")
            };
            var created = Allergy.Create(id, ParseId(row["patient_id"]), null, row["substance"], null,
                row["reaction"], row["severity"], status, ParseDate(row["noted_date"]),
                ParseUtcDate(row["noted_date"]), "seed-import");
            Ensure(created.IsSuccess, "allergies", "domain");
            clinicDb.Allergies.Add(created.Value!);
            imported++;
        }

        result.AddAdjustment("Allergy creation user set to seed-import because the CSV has no creator field.",
            imported);
        await clinicDb.SaveChangesAsync(cancellationToken);
    }

    private async Task ImportMeasurementsAsync(
        IReadOnlyList<Dictionary<string, string>> rows, JournalSeedResult result, HashSet<Guid> patients,
        HashSet<Guid> visits, CancellationToken cancellationToken)
    {
        var existing = await LoadIdsAsync(clinicDb.Measurements.IgnoreQueryFilters().Select(m => m.Id), cancellationToken);
        var imported = 0;
        foreach (var row in rows)
        {
            var id = ParseId(row["measurement_id"]);
            if (existing.Contains(id) || !ValidParents(result, "measurements", id,
                    (ParseId(row["patient_id"]), patients, "patient_id"),
                    (ParseId(row["visit_id"]), visits, "visit_id")))
            {
                continue;
            }

            var created = Measurement.Create(id, ParseId(row["patient_id"]), ParseId(row["visit_id"]),
                row["type"], row["type"], row["value"], row["unit"], null, null,
                ParseUtcDate(row["measured_at"]), ParseUtcDate(row["measured_at"]), "seed-import");
            Ensure(created.IsSuccess, "measurements", "domain");
            clinicDb.Measurements.Add(created.Value!);
            imported++;
        }

        result.AddAdjustment("Measurement type code copied from display text because the CSV has no code field.",
            imported);
        await clinicDb.SaveChangesAsync(cancellationToken);
    }

    private async Task ImportDictationsAsync(
        IReadOnlyList<Dictionary<string, string>> rows, JournalSeedResult result, HashSet<Guid> patients,
        HashSet<Guid> users, HashSet<Guid> visits, CancellationToken cancellationToken)
    {
        var existing = await LoadIdsAsync(clinicDb.JournalEntries.IgnoreQueryFilters().Select(e => e.Id), cancellationToken);
        var imported = 0;
        foreach (var row in rows)
        {
            var id = ParseId(row["dictation_id"]);
            if (existing.Contains(id) || !ValidParents(result, "dictations", id,
                    (ParseId(row["patient_id"]), patients, "patient_id"),
                    (ParseId(row["visit_id"]), visits, "visit_id"),
                    (ParseId(row["user_id"]), users, "user_id"),
                    (ParseId(row["signed_by_user_id"]), users, "signed_by_user_id")))
            {
                continue;
            }

            var created = JournalEntry.Create(id, ParseId(row["patient_id"]), ParseId(row["visit_id"]),
                row["raw_text"], row["edited_text"], row["language"], "seed-import", "n/a",
                ParseUtcDate(row["created_at"]), row["user_id"]);
            Ensure(created.IsSuccess, "dictations", "domain");
            if (ParseBoolean(row["signed"]))
            {
                var signed = created.Value!.Sign(row["signed_by_user_id"], ParseUtcDate(row["signed_at"]));
                Ensure(signed.IsSuccess, "dictations", "signature");
            }

            clinicDb.JournalEntries.Add(created.Value!);
            imported++;
        }

        result.AddAdjustment("Dictation model/version set to seed-import/n/a because the CSV omits both fields.",
            imported);
        await clinicDb.SaveChangesAsync(cancellationToken);
    }

    private async Task ImportDraftsAndProposalsAsync(
        JournalSeedResult result, CancellationToken cancellationToken)
    {
        var erikId = Guid.Parse("f7d4a8d7-162f-44e5-98a2-03e08b62e0e6");
        var linneaId = Guid.Parse("887de81f-4e9d-4b64-99de-a6383de2c334");
        var erikVisitId = Guid.Parse("369ebe71-474c-4a90-80e6-31f71d0ce16b");
        var linneaVisitId = Guid.Parse("6d73318a-bcba-4b9c-a666-d6ef9ec6056c");
        var drafts = new[]
        {
            (ParseId("seed:erik:draft-dictation"), erikId, erikVisitId,
                "patienten mår bättre efter byte till venlafaxin",
                "Patienten mår bättre efter byte till Venlafaxin."),
            (ParseId("seed:linnea:draft-dictation"), linneaId, linneaVisitId,
                "adhd behandlingen utvärderas och sömn diskuteras",
                "ADHD-behandlingen utvärderas och sömn diskuteras.")
        };
        var existingDrafts = await LoadIdsAsync(clinicDb.JournalEntries.Select(entry => entry.Id),
            cancellationToken);
        var added = 0;
        foreach (var draft in drafts)
        {
            if (existingDrafts.Contains(draft.Item1))
            {
                continue;
            }

            var entry = JournalEntry.Create(draft.Item1, draft.Item2, draft.Item3,
                draft.Item4, draft.Item5, "sv", "seed-demo", "n/a",
                new DateTimeOffset(2025, 3, 1, 9, 0, 0, TimeSpan.Zero), "seed-import");
            Ensure(entry.IsSuccess, "draft_dictations", "domain");
            clinicDb.JournalEntries.Add(entry.Value!);
            added++;
        }

        var proposalIds = await LoadIdsAsync(clinicDb.ChangeProposals.Select(proposal => proposal.Id),
            cancellationToken);
        if (await SeedErikProposalAsync(erikId, erikVisitId, proposalIds, cancellationToken))
        {
            added++;
        }
        if (await SeedLinneaProposalAsync(linneaId, linneaVisitId, proposalIds, cancellationToken))
        {
            added++;
        }
        if (await SeedConflictProposalAsync(proposalIds, cancellationToken))
        {
            added++;
        }
        result.AddAdjustment("Synthetic unsigned dictations and draft proposals added for review testing.", added);
        await clinicDb.SaveChangesAsync(cancellationToken);
    }

    private async Task<bool> SeedErikProposalAsync(Guid patientId, Guid visitId, HashSet<Guid> existing,
        CancellationToken cancellationToken)
    {
        var proposalId = ParseId("seed:change-proposal:erik");
        if (existing.Contains(proposalId))
        {
            return false;
        }

        var proposal = ChangeProposal.Create(proposalId, patientId, ChangeProposalSource.Manual,
            new DateTimeOffset(2025, 3, 1, 10, 0, 0, TimeSpan.Zero), "seed-import", true).Value!;
        var replacement = ProposedChange.Create(ParseId("seed:change-proposal:erik:medication"),
            JournalEntityNames.Medication, ProposedChangeOperation.Replace,
            Guid.Parse("651e9d95-2147-4acb-ac98-5bbf9ace6605"),
            new Dictionary<string, string?>
            {
                [ProposalFieldNames.VisitId] = visitId.ToString(),
                [ProposalFieldNames.AtcCode] = "N06AX16",
                [ProposalFieldNames.Substance] = "Venlafaxin",
                [ProposalFieldNames.DrugName] = "Venlafaxin",
                [ProposalFieldNames.Strength] = "112,5 mg",
                [ProposalFieldNames.Form] = "Depotkapsel",
                [ProposalFieldNames.Dose] = "1 kapsel",
                [ProposalFieldNames.Frequency] = "1 gång dagligen",
                [ProposalFieldNames.Route] = "Oralt",
                [ProposalFieldNames.StartDate] = "2025-03-01",
                [ProposalFieldNames.DiagnosisId] = "f3838725-319b-49af-b6cc-b8cf85a2ba17"
            }, 1m, "Testförslag: justera venlafaxin").Value!;
        Ensure(proposal.AddItem(replacement).IsSuccess, "change_proposals", "erik-replacement");
        await clinicDb.ChangeProposals.AddAsync(proposal, cancellationToken);
        return true;
    }

    private async Task<bool> SeedLinneaProposalAsync(Guid patientId, Guid visitId, HashSet<Guid> existing,
        CancellationToken cancellationToken)
    {
        var proposalId = ParseId("seed:change-proposal:linnea");
        if (existing.Contains(proposalId))
        {
            return false;
        }

        var proposal = ChangeProposal.Create(proposalId, patientId, ChangeProposalSource.Manual,
            new DateTimeOffset(2025, 3, 2, 10, 0, 0, TimeSpan.Zero), "seed-import", true).Value!;
        var diagnosis = ProposedChange.Create(ParseId("seed:change-proposal:linnea:diagnosis"),
            JournalEntityNames.Diagnosis, ProposedChangeOperation.Create, null,
            new Dictionary<string, string?>
            {
                [ProposalFieldNames.VisitId] = visitId.ToString(),
                [ProposalFieldNames.Code] = "F51.0",
                [ProposalFieldNames.Description] = "Icke-organisk insomni",
                [ProposalFieldNames.Status] = DiagnosisStatus.Active.ToString(),
                [ProposalFieldNames.OnsetDate] = "2025-03-02",
                [ProposalFieldNames.Notes] = "Påhittat testförslag"
            }, 1m, "Sömnsvårigheter finns i testutkastet").Value!;
        var dictation = ProposedChange.Create(ParseId("seed:change-proposal:linnea:dictation"),
            JournalEntityNames.Dictation, ProposedChangeOperation.Create, null,
            new Dictionary<string, string?>
            {
                [ProposalFieldNames.VisitId] = visitId.ToString(),
                [ProposalFieldNames.RawText] = "tillägg av diagnos femtioett noll",
                [ProposalFieldNames.EditedText] = "Bedömning: {{diagnos:F51.0}}.",
                [ProposalFieldNames.Language] = "sv",
                [ProposalFieldNames.Model] = "seed-demo",
                [ProposalFieldNames.ModelVersion] = "n/a"
            }, 1m, "Påhittat diktatutkast").Value!;
        Ensure(proposal.AddItem(diagnosis).IsSuccess, "change_proposals", "linnea-diagnosis");
        Ensure(proposal.AddItem(dictation).IsSuccess, "change_proposals", "linnea-dictation");
        await clinicDb.ChangeProposals.AddAsync(proposal, cancellationToken);
        return true;
    }

    private async Task<bool> SeedConflictProposalAsync(
        HashSet<Guid> existing, CancellationToken cancellationToken)
    {
        var proposalId = ParseId("seed:change-proposal:conflict");
        if (existing.Contains(proposalId))
        {
            return false;
        }

        var patientId = Guid.Parse("a6f630e2-96d5-4f3e-818e-f21711bb6289");
        var proposal = ChangeProposal.Create(proposalId, patientId, ChangeProposalSource.Manual,
            new DateTimeOffset(2025, 3, 3, 10, 0, 0, TimeSpan.Zero), "seed-import", true).Value!;
        var change = ProposedChange.Create(ParseId("seed:change-proposal:conflict:diagnosis"),
            JournalEntityNames.Diagnosis, ProposedChangeOperation.Replace,
            Guid.Parse("1c015968-a6ec-40ff-99b3-8bacb0accee0"),
            new Dictionary<string, string?>
            {
                [ProposalFieldNames.VisitId] = "dfdaf553-8b12-4092-bb6e-a8b1c894d295",
                [ProposalFieldNames.Code] = "I10.9",
                [ProposalFieldNames.Description] = "Essentiell hypertoni, uppdaterad",
                [ProposalFieldNames.Status] = DiagnosisStatus.Active.ToString(),
                [ProposalFieldNames.OnsetDate] = "2021-06-20",
                [ProposalFieldNames.Notes] = "Känd hypertoni sedan flera år"
            }, 0.9m, "Testförslag med medveten konflikt").Value!;
        change.CaptureBaseline(new Dictionary<string, string?>
        {
            [ProposalFieldNames.VisitId] = "dfdaf553-8b12-4092-bb6e-a8b1c894d295",
            [ProposalFieldNames.Code] = "I10.9",
            [ProposalFieldNames.Description] = "Essentiell hypertoni - äldre journalversion",
            [ProposalFieldNames.Status] = DiagnosisStatus.Active.ToString(),
            [ProposalFieldNames.OnsetDate] = "2021-06-20",
            [ProposalFieldNames.EndDate] = null,
            [ProposalFieldNames.Notes] = "Känd hypertoni sedan flera år"
        });
        Ensure(proposal.AddItem(change).IsSuccess, "change_proposals", "conflict");
        await clinicDb.ChangeProposals.AddAsync(proposal, cancellationToken);
        return true;
    }

    private static void ValidateReferences(
        JournalSeedResult result, HashSet<Guid> patients, HashSet<Guid> users, HashSet<Guid> visits,
        HashSet<Guid> diagnoses, HashSet<Guid> medications,
        IReadOnlyList<Dictionary<string, string>> visitRows,
        IReadOnlyList<Dictionary<string, string>> diagnosisRows,
        IReadOnlyList<Dictionary<string, string>> medicationRows,
        IReadOnlyList<Dictionary<string, string>> allergyRows,
        IReadOnlyList<Dictionary<string, string>> measurementRows,
        IReadOnlyList<Dictionary<string, string>> dictationRows)
    {
        foreach (var row in visitRows)
        {
            ValidateReference(result, "visits", row, "visit_id", "patient_id", patients);
            ValidateReference(result, "visits", row, "visit_id", "user_id", users);
        }

        foreach (var row in diagnosisRows)
        {
            ValidateReference(result, "diagnoses", row, "diagnosis_id", "patient_id", patients);
            ValidateReference(result, "diagnoses", row, "diagnosis_id", "visit_id", visits);
            ValidateReference(result, "diagnoses", row, "diagnosis_id", "diagnosed_by_user_id", users);
        }

        foreach (var row in medicationRows)
        {
            ValidateReference(result, "medications", row, "medication_id", "patient_id", patients);
            ValidateReference(result, "medications", row, "medication_id", "visit_id", visits);
            ValidateReference(result, "medications", row, "medication_id", "prescribed_by_user_id", users);
            ValidateReference(result, "medications", row, "medication_id", "indication_diagnosis_id", diagnoses);
            if (!string.IsNullOrWhiteSpace(row["replaced_by_id"]))
            {
                ValidateReference(result, "medications", row, "medication_id", "replaced_by_id", medications);
            }
        }

        foreach (var row in allergyRows)
        {
            ValidateReference(result, "allergies", row, "allergy_id", "patient_id", patients);
        }

        foreach (var row in measurementRows)
        {
            ValidateReference(result, "measurements", row, "measurement_id", "patient_id", patients);
            ValidateReference(result, "measurements", row, "measurement_id", "visit_id", visits);
        }

        foreach (var row in dictationRows)
        {
            ValidateReference(result, "dictations", row, "dictation_id", "patient_id", patients);
            ValidateReference(result, "dictations", row, "dictation_id", "visit_id", visits);
            ValidateReference(result, "dictations", row, "dictation_id", "user_id", users);
            ValidateReference(result, "dictations", row, "dictation_id", "signed_by_user_id", users);
        }
    }

    private static void ValidateReference(JournalSeedResult result, string table,
        Dictionary<string, string> row, string rowIdColumn, string referenceColumn, HashSet<Guid> known)
    {
        if (!string.IsNullOrWhiteSpace(row[referenceColumn]) && !known.Contains(ParseId(row[referenceColumn])))
        {
            result.AddOrphan(table, row[rowIdColumn], referenceColumn);
        }
    }

    private static bool ValidParents(JournalSeedResult result, string table, Guid rowId,
        params (Guid Id, HashSet<Guid> Known, string Column)[] references)
    {
        var valid = true;
        foreach (var reference in references)
        {
            if (!reference.Known.Contains(reference.Id))
            {
                valid = false;
            }
        }

        return valid;
    }

    private static DateOnly ParseDate(string value) =>
        DateOnly.ParseExact(value, "yyyy-MM-dd", Culture);

    private static async Task<HashSet<Guid>> LoadIdsAsync(IQueryable<Guid> query,
        CancellationToken cancellationToken) =>
        (await query.ToListAsync(cancellationToken)).ToHashSet();

    private static DateOnly? ParseOptionalDate(string value) =>
        string.IsNullOrWhiteSpace(value) ? null : ParseDate(value);

    private static DateTimeOffset ParseUtcDate(string value) =>
        new(ParseDate(value).ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc));

    private static bool ParseBoolean(string value) =>
        bool.Parse(value);

    private static string? NullIfEmpty(string value) =>
        string.IsNullOrWhiteSpace(value) ? null : value;

    private static DiagnosisStatus ParseDiagnosisStatus(string value) => value switch
    {
        "misstänkt" => DiagnosisStatus.Suspected,
        "aktuell" => DiagnosisStatus.Active,
        "avslutad" => DiagnosisStatus.Resolved,
        _ => throw new InvalidDataException($"Unknown diagnosis status in seed data: {value}")
    };

    private static MedicationStatus ParseMedicationStatus(string value) => value switch
    {
        "aktiv" => MedicationStatus.Active,
        "utsatt" => MedicationStatus.Discontinued,
        "avslutad" => MedicationStatus.Completed,
        _ => throw new InvalidDataException($"Unknown medication status in seed data: {value}")
    };

    private static Guid ParseId(string value)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(value);
        if (Guid.TryParse(value, out var id))
        {
            return id;
        }

        using var sha256 = SHA256.Create();
        var input = Encoding.UTF8.GetBytes(NamespaceId + ":" + value);
        var bytes = sha256.ComputeHash(input);
        return new Guid(bytes.AsSpan(0, 16));
    }

    private static void Ensure(bool condition, string table, string step)
    {
        if (!condition)
        {
            throw new InvalidDataException($"Seed validation failed for {table} during {step}.");
        }
    }
}
