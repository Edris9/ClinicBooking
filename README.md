# ClinicBooking

Ett lokalt studentprojekt för en journalapp i C#, Blazor Server och MudBlazor.
Appen använder endast påhittad testdata. Riktiga patientdata får inte användas förrän
behörighetsbedömning enligt patientdatalagen, GDPR och MDR är genomförd.

## Lösning

- `ClinicBooking.sln` innehåller den befintliga bokningslösningen och de nya journalprojekten.

## Teknik

- .NET 8
- Blazor Server med Interactive Server
- MudBlazor
- Central paketversionering via `Directory.Packages.props`
- SharedKernel med Result, paginering och gemensamma basklasser
- Påbörjat domänlager med identitetsvalidering, signering och versionshanterade diagnoser och läkemedel

## Starta det påbörjade webbskalet

```powershell
dotnet restore ClinicBooking.sln
dotnet build ClinicBooking.sln
dotnet run --project src\ClinicBooking.Web\ClinicBooking.Web.csproj
```

Öppna appen på `http://127.0.0.1:5036`. Webappen lyssnar endast lokalt.

## Projektstruktur

```text
src/
  ClinicBooking.SharedKernel/
  ClinicBooking.Web/
ClinicBooking.Domain/
ClinicBooking.Application/
ClinicBooking.Infrastructure/
ClinicBooking.API/
tests/
```

## Utvecklingsstatus

Fas 1 innehåller SharedKernel och ett Blazor Server-skal. Fas 2 är påbörjad
men inte klar: övriga domänentiteter och hantering av reservnummer återstår.
Separata journaldatabaser, inloggning och journalfunktioner är inte implementerade.
Python används inte av webbskalet och AI-integrering är uppskjuten.
Webbskalet saknar inloggning och får inte användas med patientdata.

## Designbeslut

De befintliga bokningsprojekten och deras heltals-ID behålls. En kompatibel
koppling till GUID-baserade journalpatienter måste utformas innan migrering.
Inställningarna under `src` påverkar bara de nya projekten och ändrar inte den
befintliga lösningens paketversioner eller varningsnivå.
