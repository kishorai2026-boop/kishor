[CmdletBinding()]
param(
    [string]$SiteName = "NoviqRtgApi",
    [string]$AppPoolName = "NoviqRtgApi"
)

$ErrorActionPreference = "Stop"
Import-Module WebAdministration

if (Test-Path "IIS:\Sites\$SiteName") {
    Remove-Website -Name $SiteName
}

if (Test-Path "IIS:\AppPools\$AppPoolName") {
    Remove-WebAppPool -Name $AppPoolName
}
