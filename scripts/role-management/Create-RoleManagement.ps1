[CmdletBinding()]
param(
    [string]$RepositoryRoot = "C:\NoviqRTG"
)

$ErrorActionPreference = "Stop"
$PackageRoot = Split-Path -Parent $MyInvocation.MyCommand.Path

$files = @(
    "backend/src/Noviq.Rtg.Application/RoleManagement/PagedResult.cs",
    "backend/src/Noviq.Rtg.Application/RoleManagement/PermissionListItem.cs",
    "backend/src/Noviq.Rtg.Application/RoleManagement/RoleListItem.cs",
    "backend/src/Noviq.Rtg.Application/RoleManagement/RoleDetails.cs",
    "backend/src/Noviq.Rtg.Application/RoleManagement/CreateRoleCommand.cs",
    "backend/src/Noviq.Rtg.Application/RoleManagement/UpdateRoleCommand.cs",
    "backend/src/Noviq.Rtg.Application/RoleManagement/SetRolePermissionCommand.cs",
    "backend/src/Noviq.Rtg.Application/RoleManagement/RoleMutationResult.cs",
    "backend/src/Noviq.Rtg.Application/RoleManagement/IRoleManagementService.cs",
    "backend/src/Noviq.Rtg.Application/RoleManagement/IRoleManagementWriter.cs",
    "backend/src/Noviq.Rtg.Infrastructure/RoleManagement/RoleManagementService.cs",
    "backend/src/Noviq.Rtg.Infrastructure/RoleManagement/RoleManagementWriter.cs",
    "backend/src/Noviq.Rtg.Infrastructure/RoleManagement/RoleManagementExtensions.cs",
    "backend/src/Noviq.Rtg.Api/Endpoints/RoleManagementEndpoints.cs"
)

foreach ($relativePath in $files) {
    $source = Join-Path $PackageRoot $relativePath
    $destination = Join-Path $RepositoryRoot $relativePath
    $directory = Split-Path $destination -Parent

    New-Item -ItemType Directory -Force -Path $directory |
        Out-Null

    Copy-Item -Path $source -Destination $destination -Force
    Write-Host "Created: $relativePath"
}

$programPath = Join-Path `
    $RepositoryRoot `
    "backend/src/Noviq.Rtg.Api/Program.cs"

$program = Get-Content -Raw -Path $programPath

if ($program -notmatch
    "using Noviq\.Rtg\.Infrastructure\.RoleManagement;") {
    $program = $program.Replace(
        "using Noviq.Rtg.Infrastructure.Persistence;",
        "using Noviq.Rtg.Infrastructure.Persistence;`r`nusing Noviq.Rtg.Infrastructure.RoleManagement;")
}

if ($program -notmatch "AddRoleManagement\(\)") {
    $program = $program.Replace(
        "builder.Services.AddUserManagement();",
        "builder.Services.AddUserManagement();`r`nbuilder.Services.AddRoleManagement();")
}

if ($program -notmatch "MapRoleManagementEndpoints\(\)") {
    $program = $program.Replace(
        "app.MapUserManagementWriteEndpoints();",
        "app.MapUserManagementWriteEndpoints();`r`napp.MapRoleManagementEndpoints();")
}

[System.IO.File]::WriteAllText(
    $programPath,
    $program,
    [System.Text.UTF8Encoding]::new($false))

Write-Host "Updated: backend/src/Noviq.Rtg.Api/Program.cs"
Write-Host "Next: dotnet build .\backend\Noviq.Rtg.Server.slnx"
