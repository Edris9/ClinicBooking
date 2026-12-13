# 1. Uppdaterar databasen (LocalDB) med senaste migrations
dotnet ef database update --project ClinicBooking.Infrastructure --startup-project ClinicBooking.API

# 2. Startar API och Client med watch i varsitt fönster
Start-Process powershell -ArgumentList "-NoExit", "-Command", "dotnet watch --project ClinicBooking.API"
Start-Process powershell -ArgumentList "-NoExit", "-Command", "dotnet watch --project ClinicBooking.Client"
