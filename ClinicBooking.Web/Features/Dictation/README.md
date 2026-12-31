# Webbläsardiktering

## Syfte
Låta användaren spela in ett ljudklipp, transkribera det via den fristående
STT-tjänsten och själv läsa och redigera texten innan den används.

## Innehåll
- `DictateButton`, en återanvändbar knapp med mikrofonval och synlig status.
- En liten JavaScript-modul för `getUserMedia`, `MediaRecorder` och direkt HTTP-anrop.

## Hur den används
Placera `DictateButton` intill ett textfält, skicka dess `Value` och
`ValueChanged`, och ange fältets DOM-id i `TargetId`. STT-adressen läses från
`Stt:ServiceUrl` i webbappens konfiguration. Sidan `/dictations` visar ett
fristående exempel. Journalens vanliga textfält har också knappen; de sparas
fortfarande enbart när användaren väljer formulärets vanliga Spara.

## Beroenden
- Webbläsarens `getUserMedia`, `MediaRecorder` och Fetch API.
- Den lokala `ClinicBooking.Stt`-tjänsten.
- Blazor JS interop.

## Designbeslut
Ljud skickas direkt från webbläsaren till STT-tjänsten och går aldrig via
webbappens backend. Komponenten känner inte till patienter, journal eller
databas. Texten placeras vid markören när fältet har fokus, annars sist.

## Status
Enskilda ljudklipp transkriberas av STT-tjänsten. Inget ljud eller osignerat
journalutkast sparas automatiskt.
