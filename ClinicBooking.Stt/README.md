# ClinicBooking.Stt

## Syfte
En fristående lokal tjänst som omvandlar ljud till text.

## Innehåll
- Minimal API med `POST /transcribe` och `GET /health`.
- Ljudnormalisering till 16 kHz mono PCM.
- Återanvändning av `ITranscriber` och `WhisperNetTranscriber` från `ClinicBooking.Ai`.

## Hur den används
Starta tjänsten och webbappen i varsin process. Tjänsten lyssnar på
`http://127.0.0.1:5050`; webbappen anropar den direkt från webbläsaren.
`POST /transcribe` tar emot ett multipart-fält med namnet `audio`.
Konfigurera `Stt:AllowedOrigin` för webbappens origin och
`Ai:Whisper:ModelPath` för en lokal Whisper-modell. Whisper använder svenska,
provar CUDA 12 och faller tillbaka till CPU. Standardmodellen är
`ggml-model.bin`; `q5_0` är en mindre reservmodell för ungefär 8 GB VRAM.
Whisper väljs i Development; Fake används som standard i övriga miljöer.

## Beroenden
- `ClinicBooking.Ai`
- NAudio för ljudinläsning och normalisering
- Whisper.net samt Whisper.net.Runtime.Cuda12

Tjänsten har ingen databasanslutning och refererar inte direkt till
Application-, Domain- eller Infrastructure-projekten.

## Designbeslut
Modellen laddas först vid första transkriberingen och återanvänds därefter.
En singleton-kö serialiserar transkriberingar. Tillfälliga indatafiler tas bort
efter varje anrop; transkriberad text loggas inte. HTTP-värden binder till
loopback och CORS tillåter endast den konfigurerade webbappen.

## Status
Fake- och Whisper-provider, hälsa, storleks-/längdgränser och
Problem-details-fel är implementerade. Webbläsaren skickar inspelningen som
WebM/Ogg direkt till tjänsten. STT normaliserar ljudet till WAV i minnet innan
transkribering. API:t kan även läsa WAV och format som stöds av Media Foundation.
