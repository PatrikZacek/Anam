param([string]$Repository = (Split-Path $PSScriptRoot -Parent))
$ErrorActionPreference = 'Stop'
$manifest = Get-Content -LiteralPath (Join-Path $Repository 'docs/Experiment-006F-manifest.json') -Raw | ConvertFrom-Json
foreach ($entry in @($manifest.Files) + @($manifest.PreservedEvidence)) {
    $file = Join-Path $Repository $entry.Path
    if ((Get-FileHash -LiteralPath $file -Algorithm SHA256).Hash -ne $entry.Sha256) {
        throw "SHA-256 mismatch: $($entry.Path)"
    }
}
$freeze = Get-Content -LiteralPath (Join-Path $Repository 'docs/Experiment-006F-freeze.json') -Raw | ConvertFrom-Json
foreach ($entry in $freeze.Files) {
    if ((Get-FileHash -LiteralPath (Join-Path $Repository $entry.Path) -Algorithm SHA256).Hash -ne $entry.Sha256) {
        throw "Frozen source/configuration changed: $($entry.Path)"
    }
}
$results = Get-Content -LiteralPath (Join-Path $Repository 'docs/Experiment-006F-results.json') -Raw | ConvertFrom-Json
foreach ($study in @('primary', 'controlled', 'transfer')) {
    $completion = $results.Completeness.$study
    if ($completion.Expected -ne $completion.Completed -or -not $completion.IndependentFullReplay) {
        throw "Incomplete or unreproduced study: $study"
    }
}
Write-Output 'Verified frozen source/configuration, retained earlier evidence, final artifacts and complete independently reproduced matrices. Scientific endpoints remain separate; expanded capacity is blocked.'
