$ErrorActionPreference = "Stop"
$root = $PSScriptRoot
Push-Location $root
try {
    # 1. SQL Server: starta bara om den inte redan körs
    $running = docker inspect -f "{{.State.Running}}" sql_server_container 2>$null
    if ($LASTEXITCODE -ne 0) { throw "Docker svarar inte. Starta Docker Desktop först." }
    if ($running -ne "true") {
        docker start sql_server_container | Out-Null
        Write-Output "Väntar på SQL Server (20 s)..."
        Start-Sleep -Seconds 20
    }

    # 2. STT och appen, i varsitt fönster
    $services = @(
        @{ Name = "STT"; Port = 5050; Project = "ClinicBooking.Stt\Api\ClinicBooking.Stt.Api.csproj" },
        @{ Name = "Web"; Port = 5036; Project = "ClinicBooking.Web\ClinicBooking.Web.csproj" }
    )
    foreach ($s in $services) {
        if (Get-NetTCPConnection -LocalPort $s.Port -State Listen -ErrorAction SilentlyContinue) {
            Write-Output "$($s.Name): port $($s.Port) körs redan, hoppar över."
            continue
        }
        Start-Process dotnet -ArgumentList @("run", "--project", $s.Project) -WorkingDirectory $root
        Write-Output "$($s.Name) startar..."
    }

    # 3. Vänta tills båda lyssnar, öppna sedan webbläsaren
    foreach ($s in $services) {
        for ($i = 0; $i -lt 60; $i++) {
            if (Get-NetTCPConnection -LocalPort $s.Port -State Listen -ErrorAction SilentlyContinue) { break }
            Start-Sleep -Seconds 2
        }
    }
    Start-Process "http://127.0.0.1:5036"
}
finally { Pop-Location }