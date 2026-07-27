[CmdletBinding()]
param(
    [string]$ServiceName = "NoviqRtgWorker"
)

$service = Get-Service `
    -Name $ServiceName `
    -ErrorAction SilentlyContinue

if ($service) {
    Stop-Service -Name $ServiceName -Force -ErrorAction SilentlyContinue
    sc.exe delete $ServiceName
}
