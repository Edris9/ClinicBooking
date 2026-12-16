# ClinicBooking.Domain.Tests
## Syfte
Verifierar domänens centrala regler.
## Innehåll
- ClinicBooking.Domain.Tests.csproj: xUnit-testprojekt.
- DomainRulesTests.cs: tester för nummer och signering.
- JournalPatientTests.cs: tester för separat patientidentitet och mjukradering.
- ClinicalRecordsTests.cs: tester för besök, allergier och mätvärden.
## Hur den används
Kör `dotnet test tests\ClinicBooking.Domain.Tests\ClinicBooking.Domain.Tests.csproj`.
## Beroenden
Refererar ClinicBooking.Domain och xUnit.
## Designbeslut
Tester använder syntetiska nummer och ingen patientdata.
## Status
◻ Kompletteras när domänmodellen växer.
