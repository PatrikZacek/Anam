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
# GitHub Pages lets browsers cache files for 10 minutes and offers no way to change that. Stamp every
# unfingerprinted page file (styles, modules, dotnet.js) with a hash of the site's content, so a new
# deployment is never mixed with stale copies. The sources keep ?v=dev and still run as they are.
$hashes = Get-ChildItem $Output -Recurse -File | Sort-Object FullName | ForEach-Object { (Get-FileHash $_.FullName -Algorithm SHA256).Hash }
$sha = [Security.Cryptography.SHA256]::Create()
$version = ([BitConverter]::ToString($sha.ComputeHash([Text.Encoding]::ASCII.GetBytes($hashes -join ''))) -replace '-', '').Substring(0, 12).ToLowerInvariant()
$utf8 = New-Object Text.UTF8Encoding $false
# First-party pages live in the site root and in designer/; _framework belongs to the .NET runtime.
$root = (Resolve-Path $Output).Path
$pageDirs = @($root, (Join-Path $root 'designer'))
foreach ($file in Get-ChildItem $Output -File -Include *.html, *.js -Recurse | Where-Object { $pageDirs -contains $_.DirectoryName }) {
  $text = [IO.File]::ReadAllText($file.FullName)
  if ($text.Contains('?v=dev')) { [IO.File]::WriteAllText($file.FullName, $text.Replace('?v=dev', "?v=$version"), $utf8) }
}
# Stop Jekyll from hiding the _framework folder.
New-Item -ItemType File (Join-Path $Output '.nojekyll') -Force | Out-Null

$size = (Get-ChildItem $Output -Recurse -File | Measure-Object Length -Sum).Sum / 1MB
Write-Host ("Site ready: {0} ({1:N1} MB, version {2})" -f $Output, $size, $version)
