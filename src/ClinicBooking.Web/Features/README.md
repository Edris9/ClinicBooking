# Web Features

Varje journalfeature konsumerar `IMediator` och Application-kontrakt. Ingen sida
eller komponent använder `DbContext` eller databasfrågor direkt.

Nya journalentiteter registreras som `EntityDescriptor<T>` och återanvänder
DataTable/EntityDialog/JournalEntityGrid.

