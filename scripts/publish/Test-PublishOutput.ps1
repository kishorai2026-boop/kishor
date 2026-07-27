[CmdletBinding()]
param(
    [Parameter(Mandatory)]
    [string]$Path
)

$ErrorActionPreference = "Stop"

if (-not (Test-Path $Path)) {
    throw "Publish path was not found: $Path"
}

$requiredPatterns = @(
    "Noviq.Rtg.Api*",
    "Noviq.Rtg.Worker*"
)

$forbiddenPatterns = @(
    "*appsettings.Development.json",
    "*.pdb",
    "*.user",
    ".env"
)

foreach ($pattern in $forbiddenPatterns) {
    $matches = Get-ChildItem `
        -Path $Path `
        -Filter $pattern `
        -Recurse `
        -ErrorAction SilentlyContinue

    if ($matches) {
        throw "Forbidden publish artifact found: $($matches.FullName -join ', ')"
    }
}

$secretTerms = @(
    "development-only-signing-key",
    "Use-A-Strong-Temporary-Password",
    "CHANGE_ME_STRONG_PASSWORD"
)

foreach ($file in Get-ChildItem $Path -File -Recurse) {
    if ($file.Length -gt 5MB) {
        continue
    }

    $text = Get-Content -Raw -Path $file.FullName -ErrorAction SilentlyContinue

    foreach ($term in $secretTerms) {
        if ($text -and $text.Contains($term)) {
            throw "Potential secret marker '$term' found in $($file.FullName)"
        }
    }
}

Write-Host "Publish output validation passed: $Path"
