[CmdletBinding()]
param(
    [string]$RepositoryRoot = "C:\NoviqRTG"
)

$ErrorActionPreference = "Stop"
$packageRoot = Split-Path -Parent $MyInvocation.MyCommand.Path
$backendRoot = Join-Path $RepositoryRoot "backend"
$testsRoot = Join-Path $backendRoot "tests"

New-Item -ItemType Directory -Force -Path $testsRoot | Out-Null

$domainProject = Join-Path $testsRoot "Noviq.Rtg.Domain.Tests"
$apiProject = Join-Path $testsRoot "Noviq.Rtg.Api.IntegrationTests"

if (-not (Test-Path (Join-Path $domainProject "Noviq.Rtg.Domain.Tests.csproj"))) {
    dotnet new xunit `
        --framework net10.0 `
        --name Noviq.Rtg.Domain.Tests `
        --output $domainProject
}

if (-not (Test-Path (Join-Path $apiProject "Noviq.Rtg.Api.IntegrationTests.csproj"))) {
    dotnet new xunit `
        --framework net10.0 `
        --name Noviq.Rtg.Api.IntegrationTests `
        --output $apiProject
}

Remove-Item `
    (Join-Path $domainProject "UnitTest1.cs") `
    -Force `
    -ErrorAction SilentlyContinue

Remove-Item `
    (Join-Path $apiProject "UnitTest1.cs") `
    -Force `
    -ErrorAction SilentlyContinue

dotnet add `
    (Join-Path $domainProject "Noviq.Rtg.Domain.Tests.csproj") `
    reference `
    (Join-Path $backendRoot "src\Noviq.Rtg.Domain\Noviq.Rtg.Domain.csproj")

dotnet add `
    (Join-Path $apiProject "Noviq.Rtg.Api.IntegrationTests.csproj") `
    reference `
    (Join-Path $backendRoot "src\Noviq.Rtg.Api\Noviq.Rtg.Api.csproj")

dotnet add `
    (Join-Path $apiProject "Noviq.Rtg.Api.IntegrationTests.csproj") `
    reference `
    (Join-Path $backendRoot "src\Noviq.Rtg.Application\Noviq.Rtg.Application.csproj")

dotnet add `
    (Join-Path $apiProject "Noviq.Rtg.Api.IntegrationTests.csproj") `
    reference `
    (Join-Path $backendRoot "src\Noviq.Rtg.Domain\Noviq.Rtg.Domain.csproj")

dotnet add `
    (Join-Path $apiProject "Noviq.Rtg.Api.IntegrationTests.csproj") `
    reference `
    (Join-Path $backendRoot "src\Noviq.Rtg.Infrastructure\Noviq.Rtg.Infrastructure.csproj")

dotnet add `
    (Join-Path $apiProject "Noviq.Rtg.Api.IntegrationTests.csproj") `
    package Microsoft.AspNetCore.Mvc.Testing

dotnet add `
    (Join-Path $apiProject "Noviq.Rtg.Api.IntegrationTests.csproj") `
    package Microsoft.EntityFrameworkCore.SqlServer


$files = @(
    "backend/tests/Directory.Build.props",
    "backend/tests/README.md",
    "backend/tests/Noviq.Rtg.Domain.Tests/PermissionTests.cs",
    "backend/tests/Noviq.Rtg.Domain.Tests/RoleTests.cs",
    "backend/tests/Noviq.Rtg.Domain.Tests/UserTests.cs",
    "backend/tests/Noviq.Rtg.Api.IntegrationTests/TestWebApplicationFactory.cs",
    "backend/tests/Noviq.Rtg.Api.IntegrationTests/AuthenticationApiTests.cs",
    "backend/tests/Noviq.Rtg.Api.IntegrationTests/AuthorizationApiTests.cs",
    "backend/tests/Noviq.Rtg.Api.IntegrationTests/CorrelationAndAuditApiTests.cs"
)

foreach ($relativePath in $files) {
    $source = Join-Path $packageRoot $relativePath
    $destination = Join-Path $RepositoryRoot $relativePath
    $directory = Split-Path $destination -Parent

    New-Item -ItemType Directory -Force -Path $directory | Out-Null
    Copy-Item -Path $source -Destination $destination -Force

    Write-Host "Created: $relativePath"
}

$programPath = Join-Path `
    $backendRoot `
    "src\Noviq.Rtg.Api\Program.cs"

$program = Get-Content -Raw -Path $programPath

if ($program -notmatch "public partial class Program") {
    $program = $program.TrimEnd() +
        "`r`n`r`npublic partial class Program;`r`n"

    [System.IO.File]::WriteAllText(
        $programPath,
        $program,
        [System.Text.UTF8Encoding]::new($false))

    Write-Host "Updated Program.cs for WebApplicationFactory."
}

$solutionPath = Join-Path $backendRoot "Noviq.Rtg.Server.slnx"

dotnet sln $solutionPath add `
    (Join-Path $domainProject "Noviq.Rtg.Domain.Tests.csproj")

dotnet sln $solutionPath add `
    (Join-Path $apiProject "Noviq.Rtg.Api.IntegrationTests.csproj")

Write-Host ""
Write-Host "Test foundation created."
Write-Host "Run:"
Write-Host "  dotnet test .\backend\Noviq.Rtg.Server.slnx"
