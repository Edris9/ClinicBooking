# ClinicBooking.Medicine
## Syfte
Reserverar ett separat projekt för medicinska tjänster och AI-adaptrar.
## Innehåll
- `FakeTextStructurer.cs`: fast, deterministiskt testförslag utan AI/GPU.
## Hur den används
Projektet ingår i ClinicBooking.sln. Fake-adaptern kan användas i tester utan
att koppla Python, mikrofon, Whisper eller Ollama.
## Beroenden
Refererar Domain, SharedKernel och Application.
## Designbeslut
Inga Python- eller AI-beroenden läggs till före senare faser.
## Status
◻ AI-koppling är inte implementerad. FakeTextStructurer är endast testadapter.
