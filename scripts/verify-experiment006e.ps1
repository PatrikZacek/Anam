param([string]$Repository = (Split-Path $PSScriptRoot -Parent))
$ErrorActionPreference = 'Stop'
$manifest = Get-Content -LiteralPath (Join-Path $Repository 'docs/Experiment-006E-manifest.json') -Raw | ConvertFrom-Json
foreach ($entry in @($manifest.Files) + @($manifest.PriorEvidence)) {
    $file = Join-Path $Repository $entry.Path
    if ((Get-FileHash -LiteralPath $file -Algorithm SHA256).Hash -ne $entry.Sha256) {
        throw "SHA-256 mismatch: $($entry.Path)"
    }
}
$freeze = Get-Content -LiteralPath (Join-Path $Repository 'docs/Experiment-006E-freeze.json') -Raw | ConvertFrom-Json
if ((Get-FileHash -LiteralPath (Join-Path $Repository 'docs/Experiment-006E-preregistration.md')).Hash -ne $freeze.PreregistrationSha256) {
    throw 'Preregistration differs from frozen configuration.'
}
foreach ($entry in $freeze.Files) {
    if ((Get-FileHash -LiteralPath (Join-Path $Repository $entry.Path)).Hash -ne $entry.Sha256) {
        throw "Frozen source changed: $($entry.Path)"
    }
}
Write-Output "PASS: $($manifest.Files.Count) artifact/source hashes, $($manifest.PriorEvidence.Count) preserved prior files, and frozen preregistration verified."
