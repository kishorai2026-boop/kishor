[CmdletBinding()]
param(
    [string]$RepositoryRoot = "C:\NoviqRTG"
)

$ErrorActionPreference = "Stop"

& (Join-Path $PSScriptRoot "Publish-Windows.ps1") `
    -RepositoryRoot $RepositoryRoot

& (Join-Path $PSScriptRoot "Publish-Linux.ps1") `
    -RepositoryRoot $RepositoryRoot
