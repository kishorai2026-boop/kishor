[CmdletBinding()]
param(
    [string]$ConnectionString = $env:ConnectionStrings__RtgDatabase,
    [string]$JwtSigningKey = $env:Jwt__SigningKey
)

$errors = [System.Collections.Generic.List[string]]::new()

if ([string]::IsNullOrWhiteSpace($ConnectionString)) {
    $errors.Add("ConnectionStrings__RtgDatabase is required.")
}

if ([string]::IsNullOrWhiteSpace($JwtSigningKey)) {
    $errors.Add("Jwt__SigningKey is required.")
}
elseif ([Text.Encoding]::UTF8.GetByteCount($JwtSigningKey) -lt 32) {
    $errors.Add("Jwt__SigningKey must contain at least 32 UTF-8 bytes.")
}

if ($errors.Count -gt 0) {
    $errors | ForEach-Object { Write-Error $_ }
    exit 1
}

Write-Host "Production configuration validation passed."
