FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS base
WORKDIR /app
EXPOSE 8080

FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src
COPY . .
RUN dotnet restore ClinicBooking.sln
RUN dotnet publish ClinicBooking.Web/ClinicBooking.Web.csproj \
    --configuration Release --output /app/publish --no-restore

FROM base AS final
COPY --from=build /app/publish .
ENTRYPOINT ["dotnet", "ClinicBooking.Web.dll"]
