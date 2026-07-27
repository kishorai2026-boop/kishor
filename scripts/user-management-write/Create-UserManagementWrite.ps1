[CmdletBinding()]
param(
    [string]$RepositoryRoot = "C:\NoviqRTG"
)

$ErrorActionPreference = "Stop"
$PackageRoot = Split-Path -Parent $MyInvocation.MyCommand.Path

$files = @(
    "backend/src/Noviq.Rtg.Application/UserManagement/UserMutationResult.cs",
    "backend/src/Noviq.Rtg.Application/UserManagement/CreateUserCommand.cs",
    "backend/src/Noviq.Rtg.Application/UserManagement/UpdateUserCommand.cs",
    "backend/src/Noviq.Rtg.Application/UserManagement/ResetUserPasswordCommand.cs",
    "backend/src/Noviq.Rtg.Application/UserManagement/SetUserRoleCommand.cs",
    "backend/src/Noviq.Rtg.Application/UserManagement/IUserManagementWriter.cs",
    "backend/src/Noviq.Rtg.Infrastructure/UserManagement/UserManagementWriter.cs",
    "backend/src/Noviq.Rtg.Api/Endpoints/UserManagementWriteEndpoints.cs"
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

$extensionsPath = Join-Path `
    $RepositoryRoot `
    "backend/src/Noviq.Rtg.Infrastructure/UserManagement/UserManagementExtensions.cs"

$extensions = Get-Content -Raw -Path $extensionsPath

if ($extensions -notmatch "IUserManagementWriter") {
    $extensions = $extensions.Replace(
        "services.AddScoped<`r`n            IUserManagementService,`r`n            UserManagementService>();",
        "services.AddScoped<`r`n            IUserManagementService,`r`n            UserManagementService>();`r`n`r`n        services.AddScoped<`r`n            IUserManagementWriter,`r`n            UserManagementWriter>();")
}

[System.IO.File]::WriteAllText(
    $extensionsPath,
    $extensions,
    [System.Text.UTF8Encoding]::new($false))

$programPath = Join-Path `
    $RepositoryRoot `
    "backend/src/Noviq.Rtg.Api/Program.cs"

$program = Get-Content -Raw -Path $programPath

if ($program -notmatch "MapUserManagementWriteEndpoints\(\)") {
    $program = $program.Replace(
        "app.MapUserManagementEndpoints();",
        "app.MapUserManagementEndpoints();`r`napp.MapUserManagementWriteEndpoints();")
}

[System.IO.File]::WriteAllText(
    $programPath,
    $program,
    [System.Text.UTF8Encoding]::new($false))

Write-Host "Updated registrations and endpoint mapping."
Write-Host "Next: dotnet build .\backend\Noviq.Rtg.Server.slnx"
