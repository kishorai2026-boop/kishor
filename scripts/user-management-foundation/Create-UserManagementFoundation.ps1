[CmdletBinding()]
param(
    [string]$RepositoryRoot = "C:\NoviqRTG"
)

$ErrorActionPreference = "Stop"
$PackageRoot = Split-Path -Parent $MyInvocation.MyCommand.Path

$files = @(
    "backend/src/Noviq.Rtg.Application/UserManagement/PagedResult.cs",
    "backend/src/Noviq.Rtg.Application/UserManagement/UserListItem.cs",
    "backend/src/Noviq.Rtg.Application/UserManagement/UserDetails.cs",
    "backend/src/Noviq.Rtg.Application/UserManagement/IUserManagementService.cs",
    "backend/src/Noviq.Rtg.Infrastructure/UserManagement/UserManagementExtensions.cs",
    "backend/src/Noviq.Rtg.Infrastructure/UserManagement/UserManagementService.cs",
    "backend/src/Noviq.Rtg.Api/Endpoints/UserManagementEndpoints.cs"
)

foreach ($relativePath in $files) {
    $source = Join-Path $PackageRoot $relativePath
    $destination = Join-Path $RepositoryRoot $relativePath
    $destinationDirectory = Split-Path $destination -Parent

    New-Item -ItemType Directory -Force -Path $destinationDirectory |
        Out-Null

    Copy-Item -Path $source -Destination $destination -Force
    Write-Host "Created: $relativePath"
}

$programPath = Join-Path `
    $RepositoryRoot `
    "backend/src/Noviq.Rtg.Api/Program.cs"

$program = Get-Content -Raw -Path $programPath

if ($program -notmatch "using Noviq\.Rtg\.Infrastructure\.UserManagement;") {
    $program = $program.Replace(
        "using Noviq.Rtg.Infrastructure.Persistence;",
        "using Noviq.Rtg.Infrastructure.Persistence;`r`nusing Noviq.Rtg.Infrastructure.UserManagement;")
}

if ($program -notmatch "AddUserManagement\(\)") {
    $program = $program.Replace(
        "builder.Services.AddRtgAuthorization();",
        "builder.Services.AddRtgAuthorization();`r`nbuilder.Services.AddUserManagement();")
}

if ($program -notmatch "MapUserManagementEndpoints\(\)") {
    $program = $program.Replace(
        "app.MapAuthenticationEndpoints();",
        "app.MapAuthenticationEndpoints();`r`napp.MapUserManagementEndpoints();")
}

[System.IO.File]::WriteAllText(
    $programPath,
    $program,
    [System.Text.UTF8Encoding]::new($false))

Write-Host "Updated: backend/src/Noviq.Rtg.Api/Program.cs"
Write-Host
Write-Host "Next:"
Write-Host "dotnet build .\backend\Noviq.Rtg.Server.slnx"
