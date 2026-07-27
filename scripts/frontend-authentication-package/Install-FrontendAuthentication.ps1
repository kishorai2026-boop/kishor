[CmdletBinding()]
param([string]$RepositoryRoot = "C:\NoviqRTG")
$ErrorActionPreference = "Stop"
$packageRoot = Split-Path -Parent $MyInvocation.MyCommand.Path
$sourceRoot = Join-Path $packageRoot "frontend"
$destinationRoot = Join-Path $RepositoryRoot "frontend"
Get-ChildItem -Path $sourceRoot -File -Recurse | ForEach-Object {
    $relative = $_.FullName.Substring($sourceRoot.Length).TrimStart("\", "/")
    $destination = Join-Path $destinationRoot $relative
    New-Item -ItemType Directory -Path (Split-Path $destination -Parent) -Force | Out-Null
    Copy-Item -Path $_.FullName -Destination $destination -Force
    Write-Host "Updated: frontend\$relative"
}
Write-Host ""
Write-Host "Frontend authentication installed."
