# Builds the static playground site into artifacts/site (ready for GitHub Pages under /Anam/).
#   powershell -ExecutionPolicy Bypass -File playground/build.ps1
param([string]$Output = (Join-Path $PSScriptRoot 'artifacts/site'))
$ErrorActionPreference = 'Stop'

$publish = Join-Path $PSScriptRoot 'artifacts/publish'
dotnet run --project (Join-Path $PSScriptRoot 'tests/Anam.Playground.Tests') -c Release
if ($LASTEXITCODE) { throw 'Playground tests failed.' }

if (Test-Path $publish) { Remove-Item $publish -Recurse -Force }
dotnet publish (Join-Path $PSScriptRoot 'src/Anam.Playground.Wasm') -c Release -o $publish -nologo
if ($LASTEXITCODE) { throw 'Publish failed.' }

if (Test-Path $Output) { Remove-Item $Output -Recurse -Force }
New-Item -ItemType Directory -Force $Output | Out-Null
Copy-Item (Join-Path $publish 'wwwroot/*') $Output -Recurse
# GitHub Pages serves files as-is; drop precompressed copies and keep the site small.
Get-ChildItem $Output -Recurse -Include *.br, *.gz | Remove-Item
# Stop Jekyll from hiding the _framework folder.
New-Item -ItemType File (Join-Path $Output '.nojekyll') -Force | Out-Null

$size = (Get-ChildItem $Output -Recurse -File | Measure-Object Length -Sum).Sum / 1MB
Write-Host ("Site ready: {0} ({1:N1} MB)" -f $Output, $size)
