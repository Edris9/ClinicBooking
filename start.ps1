dotnet restore ClinicBooking.sln
dotnet ef database update `
  --project ClinicBooking.Infrastructure\ClinicBooking.Infrastructure.csproj `
  --startup-project ClinicBooking.Infrastructure\ClinicBooking.Infrastructure.csproj `
  --context ClinicDbContext
dotnet run --project ClinicBooking.Web\ClinicBooking.Web.csproj
