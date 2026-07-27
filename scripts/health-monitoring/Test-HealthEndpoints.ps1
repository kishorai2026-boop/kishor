[CmdletBinding()]
param(
    [string]$BaseUrl = "http://localhost:5109"
)

$ErrorActionPreference = "Stop"

$endpoints = @(
    "/health/live",
    "/health/ready",
    "/health/database",
    "/api/system/info"
)

foreach ($endpoint in $endpoints) {
    $uri = "$($BaseUrl.TrimEnd('/'))$endpoint"

    $response = Invoke-WebRequest `
        -Uri $uri `
        -UseBasicParsing

    if ($response.StatusCode -ne 200) {
        throw "$endpoint returned HTTP $($response.StatusCode)."
    }

    Write-Host "PASS $endpoint"
    Write-Host $response.Content
}
