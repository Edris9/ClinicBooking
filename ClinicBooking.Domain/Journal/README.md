# Journal
## Syfte
Innehåller påbörjade domänregler för patientidentifiering och journalanteckningar.
## Innehåll
- PersonNumber.cs: datum- och Luhnvalidering för person- och samordningsnummer.
- Address.cs: gemensamt värdeobjekt för patientens adresser.
- ClinicalRecord.cs: gemensamma metadata och regler för ersättning av kliniska poster.
- Diagnosis.cs: diagnosdata och status.
- Medication.cs: läkemedelsordination och status.
- JournalEntry.cs: utkast, redigering och signering.
- JournalAddendum.cs: oföränderligt tillägg till signerad anteckning.
## Hur den används
Anropa `PersonNumber.Create` eller `JournalEntry.Create` och kontrollera resultatet.
## Beroenden
Refererar ClinicBooking.SharedKernel; ingår i ClinicBooking.Domain.
## Designbeslut
Nummer kräver tolv siffror. Reservnummer stöds inte förrän valideringsreglerna är definierade.
Adressens obligatoriska fält valideras utan att anta ett svenskt postnummerformat.
Signerad text kan inte ändras genom domänens publika gränssnitt.
Diagnoser och ordinationer ändras genom en ny post; den gamla länkas till ersättaren.
Databasens transaktion måste senare spara båda posterna atomärt.
Mjukradering markerar posten och bevarar innehållet; databasfilter tillkommer i Fas 3.
## Status
◻ Fas 2 pågår; övriga entiteter, historik och reservnummer återstår.
