[CmdletBinding()]
param(
    [string]$RepositoryRoot = "C:\NoviqRTG"
)

$ErrorActionPreference = "Stop"
$outputRoot = Join-Path $RepositoryRoot "artifacts\publish\linux-x64"

Remove-Item $outputRoot -Recurse -Force -ErrorAction SilentlyContinue
New-Item -ItemType Directory -Force -Path $outputRoot | Out-Null

dotnet publish `
    (Join-Path $RepositoryRoot "backend\src\Noviq.Rtg.Api\Noviq.Rtg.Api.csproj") `
    -c Release `
    -r linux-x64 `
    --self-contained true `
    -o (Join-Path $outputRoot "api")

dotnet publish `
    (Join-Path $RepositoryRoot "backend\src\Noviq.Rtg.Worker\Noviq.Rtg.Worker.csproj") `
    -c Release `
    -r linux-x64 `
    --self-contained true `
    -o (Join-Path $outputRoot "worker")

Remove-Item `
    (Join-Path $outputRoot "api\appsettings.Development.json") `
    -Force `
    -ErrorAction SilentlyContinue

Remove-Item `
    (Join-Path $outputRoot "worker\appsettings.Development.json") `
    -Force `
    -ErrorAction SilentlyContinue

$symbolsRoot = Join-Path `
    $RepositoryRoot `
    "artifacts\symbols\linux-x64"

Remove-Item `
    $symbolsRoot `
    -Recurse `
    -Force `
    -ErrorAction SilentlyContinue

New-Item `
    -ItemType Directory `
    -Force `
    -Path $symbolsRoot |
    Out-Null

Get-ChildItem `
    -Path $outputRoot `
    -Filter "*.pdb" `
    -File `
    -Recurse |
    ForEach-Object {
        $resolvedOutputRoot =
            (Resolve-Path $outputRoot).Path.TrimEnd(
                [System.IO.Path]::DirectorySeparatorChar,
                [System.IO.Path]::AltDirectorySeparatorChar)

        $relativePath = $_.FullName.Substring(
            $resolvedOutputRoot.Length
        ).TrimStart(
            [System.IO.Path]::DirectorySeparatorChar,
            [System.IO.Path]::AltDirectorySeparatorChar)

        $destination = Join-Path `
            $symbolsRoot `
            $relativePath

        New-Item `
            -ItemType Directory `
            -Force `
            -Path (Split-Path $destination -Parent) |
            Out-Null

        Move-Item `
            -Path $_.FullName `
            -Destination $destination `
            -Force
    }

& (Join-Path $PSScriptRoot "Test-PublishOutput.ps1") `
    -Path $outputRoot
