[CmdletBinding()]
param(
    [string]$PublishPath = "C:\NoviqRTG\artifacts\publish\win-x64\worker",
    [string]$InstallPath = "C:\Program Files\NOVIQ\NoviqRtg\Worker",
    [string]$ServiceName = "NoviqRtgWorker"
)

$ErrorActionPreference = "Stop"

New-Item -ItemType Directory -Force -Path $InstallPath |
    Out-Null

Copy-Item `
    -Path (Join-Path $PublishPath "*") `
    -Destination $InstallPath `
    -Recurse `
    -Force

$executable = Join-Path $InstallPath "Noviq.Rtg.Worker.exe"

if (Get-Service -Name $ServiceName -ErrorAction SilentlyContinue) {
    Stop-Service -Name $ServiceName -Force -ErrorAction SilentlyContinue
    sc.exe delete $ServiceName | Out-Null
    Start-Sleep -Seconds 2
}

sc.exe create `
    $ServiceName `
    binPath= "`"$executable`"" `
    start= auto `
    DisplayName= "Noviq RTG Worker" | Out-Null

sc.exe failure `
    $ServiceName `
    reset= 86400 `
    actions= restart/5000/restart/15000/restart/60000 | Out-Null

Start-Service -Name $ServiceName
Get-Service -Name $ServiceName
