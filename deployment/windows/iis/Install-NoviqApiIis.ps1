[CmdletBinding()]
param(
    [string]$PublishPath = "C:\NoviqRTG\artifacts\publish\win-x64\api",
    [string]$SiteName = "NoviqRtgApi",
    [string]$AppPoolName = "NoviqRtgApi",
    [string]$PhysicalPath = "C:\Program Files\NOVIQ\NoviqRtg\Api",
    [int]$Port = 8080
)

$ErrorActionPreference = "Stop"

Import-Module WebAdministration

New-Item -ItemType Directory -Force -Path $PhysicalPath |
    Out-Null

Copy-Item `
    -Path (Join-Path $PublishPath "*") `
    -Destination $PhysicalPath `
    -Recurse `
    -Force

if (-not (Test-Path "IIS:\AppPools\$AppPoolName")) {
    New-WebAppPool -Name $AppPoolName
}

Set-ItemProperty `
    "IIS:\AppPools\$AppPoolName" `
    -Name managedRuntimeVersion `
    -Value ""

if (-not (Test-Path "IIS:\Sites\$SiteName")) {
    New-Website `
        -Name $SiteName `
        -Port $Port `
        -PhysicalPath $PhysicalPath `
        -ApplicationPool $AppPoolName
}

Write-Host "IIS site installed: http://localhost:$Port"
Write-Host "Configure production environment variables before external access."
