[CmdletBinding()]
param(
    [string]$RepositoryRoot = "C:\NoviqRTG"
)

$ErrorActionPreference = "Stop"
$packageRoot = Split-Path -Parent $MyInvocation.MyCommand.Path

$apiProject = Join-Path $RepositoryRoot `
    "backend\src\Noviq.Rtg.Api\Noviq.Rtg.Api.csproj"

$workerProject = Join-Path $RepositoryRoot `
    "backend\src\Noviq.Rtg.Worker\Noviq.Rtg.Worker.csproj"

$packages = @(
    "Serilog.AspNetCore",
    "Serilog.Settings.Configuration",
    "Serilog.Sinks.Console",
    "Serilog.Sinks.File",
    "Serilog.Sinks.Async",
    "Serilog.Enrichers.Environment",
    "Serilog.Enrichers.Process",
    "Serilog.Enrichers.Thread"
)

foreach ($package in $packages) {
    dotnet add $apiProject package $package
    dotnet add $workerProject package $package
}

$files = @(
    "backend/src/Noviq.Rtg.Infrastructure/Logging/LoggingPathResolver.cs",
    "backend/src/Noviq.Rtg.Infrastructure/Logging/LoggingBootstrap.cs",
    "backend/src/Noviq.Rtg.Api/Middleware/GlobalExceptionMiddleware.cs",
    "backend/src/Noviq.Rtg.Api/Middleware/RequestLoggingMiddleware.cs",
    "backend/src/Noviq.Rtg.Api/Middleware/SecurityHeadersMiddleware.cs",
    "backend/src/Noviq.Rtg.Api/Program.cs",
    "backend/src/Noviq.Rtg.Worker/Program.cs",
    "backend/src/Noviq.Rtg.Worker/Worker.cs",
    "backend/src/Noviq.Rtg.Api/appsettings.json",
    "backend/src/Noviq.Rtg.Api/appsettings.Development.json",
    "backend/src/Noviq.Rtg.Worker/appsettings.json",
    "backend/src/Noviq.Rtg.Worker/appsettings.Development.json"
)

foreach ($relativePath in $files) {
    $source = Join-Path $packageRoot $relativePath
    $destination = Join-Path $RepositoryRoot $relativePath
    $directory = Split-Path $destination -Parent

    New-Item -ItemType Directory -Force -Path $directory |
        Out-Null

    Copy-Item -Path $source -Destination $destination -Force
    Write-Host "Updated: $relativePath"
}

Write-Host ""
Write-Host "Production logging installed."
Write-Host "Next:"
Write-Host "  dotnet build .\backend\Noviq.Rtg.Server.slnx"
Write-Host "  dotnet test  .\backend\Noviq.Rtg.Server.slnx"
