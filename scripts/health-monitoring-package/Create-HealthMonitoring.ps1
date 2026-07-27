[CmdletBinding()]
param(
    [string]$RepositoryRoot = "C:\NoviqRTG"
)

$ErrorActionPreference = "Stop"
$packageRoot = Split-Path -Parent $MyInvocation.MyCommand.Path

$files = @(
    "backend/src/Noviq.Rtg.Api/Health/HealthResponseWriter.cs",
    "backend/src/Noviq.Rtg.Api/Endpoints/SystemEndpoints.cs",
    "backend/src/Noviq.Rtg.Api/Program.cs",
    "backend/src/Noviq.Rtg.Infrastructure/Health/LogDirectoryHealthCheck.cs",
    "backend/src/Noviq.Rtg.Infrastructure/DependencyInjection.cs",
    "backend/src/Noviq.Rtg.Worker/Health/WorkerHealthState.cs",
    "backend/src/Noviq.Rtg.Worker/Health/WorkerHeartbeatFile.cs",
    "backend/src/Noviq.Rtg.Worker/Program.cs",
    "backend/src/Noviq.Rtg.Worker/Worker.cs",
    "backend/tests/Noviq.Rtg.Api.IntegrationTests/HealthMonitoringApiTests.cs",
    "scripts/health-monitoring/Test-HealthEndpoints.ps1",
    "scripts/health-monitoring/README.md"
)

foreach ($relativePath in $files) {
    $source = Join-Path $packageRoot $relativePath
    $destination = Join-Path $RepositoryRoot $relativePath

    New-Item `
        -ItemType Directory `
        -Force `
        -Path (Split-Path $destination -Parent) |
        Out-Null

    Copy-Item `
        -Path $source `
        -Destination $destination `
        -Force

    Write-Host "Updated: $relativePath"
}

Write-Host ""
Write-Host "Health monitoring foundation installed."
