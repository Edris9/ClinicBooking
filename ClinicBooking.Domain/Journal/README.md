# Journal
## Syfte
Innehåller påbörjade domänregler för patientidentifiering och journalanteckningar.
## Innehåll
- PersonNumber.cs: datum- och Luhnvalidering för person- och samordningsnummer.
- PatientIdentifier.cs och ReserveNumber.cs: explicita identitetstyper och lokalt reservnummer.
- Address.cs: gemensamt värdeobjekt för patientens adresser.
- JournalPatient.cs: journalens separata patientidentitet och mjukradering.
- JournalUser.cs: separat användarmetadata utan autentiseringsuppgifter.
- PatientContact.cs: kontaktuppgifter och adresser.
- PatientDetails.cs: demografi, närstående, ställföreträdare, vårdrelation, samtycke, försäkring och flaggor.
- ClinicalRecord.cs: gemensamma metadata och regler för ersättning av kliniska poster.
- Diagnosis.cs: diagnosdata och status.
- Medication.cs: läkemedelsordination och status.
- Visit.cs: besök och besöksstatus.
- Allergy.cs: allergi eller intolerans.
- Measurement.cs: observation med värde, enhet och tidpunkt.
- Vaccination.cs: vaccininformation och administrering.
- Procedure.cs: åtgärd med KVÅ-kod.
- Referral.cs: remiss och status.
- Document.cs: dokumentmetadata utan filinnehåll.
- AuditLog.cs: oföränderlig logghändelse och utfall.
- JournalEntry.cs: utkast, redigering och signering.
- JournalAddendum.cs: oföränderligt tillägg till signerad anteckning.
## Hur den används
Anropa `PersonNumber.Create` eller `JournalEntry.Create` och kontrollera resultatet.
## Beroenden
Refererar ClinicBooking.SharedKernel; ingår i ClinicBooking.Domain.
## Designbeslut
Person- och samordningsnummer kräver tolv siffror och Luhn. Som lokalt studentantagande
kräver reservnummer tolv siffror men har ingen kontrollsiffra eller härlett födelsedatum.
Detta är inte en nationell standard; tilldelning och unikhet återstår i senare faser.
Adressens obligatoriska fält valideras utan att anta ett svenskt postnummerformat.
JournalPatient använder GUID och har ingen koppling till den befintliga bokningspatienten.
Signerad text kan inte ändras genom domänens publika gränssnitt.
Diagnoser och ordinationer ändras genom en ny post; den gamla länkas till ersättaren.
Databasens transaktion måste senare spara båda posterna atomärt.
Mjukradering markerar posten och bevarar innehållet; databasfilter tillkommer i Fas 3.
AuditLog är oföränderlig i domänen; lagrets append-only-skydd och läsloggning tillkommer i senare faser.
RowVersion är en databasskapad token; mappning och samtidighetskontroll tillkommer i Fas 3.
## Status
✔ Vaccination, Procedure, Referral och Document finns i domänen och databasmappningen.
✔ EntityDescriptor-registrering och generell UI finns för samtliga fyra entiteter.
Kvar för dessa entiteter: ingen domän- eller descriptorimplementering.
