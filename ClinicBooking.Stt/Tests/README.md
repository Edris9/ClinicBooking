# ClinicBooking.Stt.Tests

## Syfte
Verifiera STT-endpoints, transkriberare, knapp och projektgränser.

## Innehåll
API-integrationstester, bUnit-komponentstester, villkorligt Whisper-prov och
arkitekturtest som kontrollerar referenserna för API och Button.

## Hur den används
Kör `dotnet test ClinicBooking.Stt\Tests\ClinicBooking.Stt.Tests.csproj`.
Hela sviten körs med `dotnet test ClinicBooking.sln`.

## Beroenden
.NET Test SDK, xUnit, bUnit, ASP.NET Core TestHost samt referenser till
ClinicBooking.Stt.Api och ClinicBooking.Stt.Button.

## Designbeslut
API-tester använder Fake som standard och testar gränser/felkoder utan databas.
Whisper-provet hoppas över om Windows, ljudfil eller lokal modell saknas.

## Status
Arkitekturtestet bekräftar att produktionsprojekten inte refererar
ClinicBooking-lager, MediatR eller EF Core.
