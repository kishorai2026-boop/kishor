[CmdletBinding()]
param(
    [string]$RepositoryRoot = "C:\NoviqRTG"
)

$ErrorActionPreference = "Stop"
$packageRoot = Split-Path -Parent $MyInvocation.MyCommand.Path

$workerProject = Join-Path $RepositoryRoot `
    "backend\src\Noviq.Rtg.Worker\Noviq.Rtg.Worker.csproj"

dotnet add $workerProject package Microsoft.Extensions.Hosting.WindowsServices
dotnet add $workerProject package Microsoft.Extensions.Hosting.Systemd

$files = @(
    ".github/workflows/deployment-validation.yml",

    "backend/src/Noviq.Rtg.Api/Properties/PublishProfiles/api-win-x64.pubxml",
    "backend/src/Noviq.Rtg.Api/Properties/PublishProfiles/api-linux-x64.pubxml",
    "backend/src/Noviq.Rtg.Api/Properties/PublishProfiles/api-iis-win-x64.pubxml",

    "backend/src/Noviq.Rtg.Worker/Properties/PublishProfiles/worker-win-x64.pubxml",
    "backend/src/Noviq.Rtg.Worker/Properties/PublishProfiles/worker-linux-x64.pubxml",
    "backend/src/Noviq.Rtg.Worker/Program.cs",

    "deployment/profiles/api-win-x64.pubxml",
    "deployment/profiles/api-linux-x64.pubxml",
    "deployment/profiles/api-iis-win-x64.pubxml",
    "deployment/profiles/worker-win-x64.pubxml",
    "deployment/profiles/worker-linux-x64.pubxml",

    "deployment/windows/iis/web.config.template",
    "deployment/windows/iis/Install-NoviqApiIis.ps1",
    "deployment/windows/iis/Uninstall-NoviqApiIis.ps1",
    "deployment/windows/worker/Install-NoviqWorkerService.ps1",
    "deployment/windows/worker/Uninstall-NoviqWorkerService.ps1",

    "deployment/linux/nginx/noviq-rtg.conf",
    "deployment/linux/systemd/noviq-rtg-api.service",
    "deployment/linux/systemd/noviq-rtg-worker.service",
    "deployment/linux/install.sh",

    "deployment/docker/Dockerfile.api",
    "deployment/docker/Dockerfile.worker",
    "deployment/docker/docker-compose.yml",
    "deployment/docker/.env.example",

    "deployment/configuration/api.production.example.json",
    "deployment/configuration/worker.production.example.json",
    "deployment/README.md",

    "scripts/publish/Publish-Windows.ps1",
    "scripts/publish/Publish-Linux.ps1",
    "scripts/publish/Publish-All.ps1",
    "scripts/publish/Validate-ProductionConfiguration.ps1",
    "scripts/publish/Test-PublishOutput.ps1",
    "scripts/publish/README.md"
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
Write-Host "Deployment foundation installed."
Write-Host "Next:"
Write-Host "  dotnet build .\backend\Noviq.Rtg.Server.slnx"
Write-Host "  .\scripts\publish\Publish-Windows.ps1"
