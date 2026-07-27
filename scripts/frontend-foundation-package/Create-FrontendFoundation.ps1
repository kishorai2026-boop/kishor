[CmdletBinding()]
param(
    [string]$RepositoryRoot = "C:\NoviqRTG"
)

$ErrorActionPreference = "Stop"
$packageRoot = Split-Path -Parent $MyInvocation.MyCommand.Path

$files = Get-ChildItem `
    -Path (Join-Path $packageRoot "frontend") `
    -File `
    -Recurse

foreach ($file in $files) {
    $relativePath = $file.FullName.Substring(
        (Join-Path $packageRoot "frontend").Length
    ).TrimStart("\", "/")

    $destination = Join-Path `
        $RepositoryRoot `
        (Join-Path "frontend" $relativePath)

    New-Item `
        -ItemType Directory `
        -Force `
        -Path (Split-Path $destination -Parent) |
        Out-Null

    Copy-Item `
        -Path $file.FullName `
        -Destination $destination `
        -Force

    Write-Host "Updated: frontend\$relativePath"
}

$workflowSource = Join-Path `
    $packageRoot `
    ".github\workflows\frontend-validation.yml"

$workflowDestination = Join-Path `
    $RepositoryRoot `
    ".github\workflows\frontend-validation.yml"

New-Item `
    -ItemType Directory `
    -Force `
    -Path (Split-Path $workflowDestination -Parent) |
    Out-Null

Copy-Item `
    -Path $workflowSource `
    -Destination $workflowDestination `
    -Force

Write-Host "Updated: .github\workflows\frontend-validation.yml"
Write-Host ""
Write-Host "Frontend foundation installed."
