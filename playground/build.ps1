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
# Rerun the Study fetches the registered plans and archived runs from the frozen study, copied byte for byte.
# The page's C# checks each file against the SHA-256 the study recorded before running anything.
$study = Join-Path $PSScriptRoot '../research/learning-to-learn-v1'
$data = Join-Path $Output 'study/data'
New-Item -ItemType Directory -Force $data | Out-Null
Copy-Item (Join-Path $study 'plans/confirmation-v1.json') $data
Copy-Item (Join-Path $study 'plans/round1.json') $data
Copy-Item (Join-Path $study 'runs/confirmation-main/histories.jsonl') (Join-Path $data 'confirmation-histories.jsonl')
Copy-Item (Join-Path $study 'runs/round1/histories.jsonl') (Join-Path $data 'round1-histories.jsonl')
# GitHub Pages lets browsers cache files for 10 minutes and offers no way to change that. Stamp every
# unfingerprinted page file (styles, modules, dotnet.js) with a hash of the site's content, so a new
# deployment is never mixed with stale copies. The sources keep ?v=dev and still run as they are.
$hashes = Get-ChildItem $Output -Recurse -File | Sort-Object FullName | ForEach-Object { (Get-FileHash $_.FullName -Algorithm SHA256).Hash }
$sha = [Security.Cryptography.SHA256]::Create()
$version = ([BitConverter]::ToString($sha.ComputeHash([Text.Encoding]::ASCII.GetBytes($hashes -join ''))) -replace '-', '').Substring(0, 12).ToLowerInvariant()
$utf8 = New-Object Text.UTF8Encoding $false
# First-party pages live in the site root, designer/, study/, cookies/, drawing/ and motion/; _framework belongs to the .NET runtime.
$root = (Resolve-Path $Output).Path
$pageDirs = @($root, (Join-Path $root 'designer'), (Join-Path $root 'study'), (Join-Path $root 'cookies'), (Join-Path $root 'drawing'), (Join-Path $root 'motion'))
foreach ($file in Get-ChildItem $Output -File -Include *.html, *.js -Recurse | Where-Object { $pageDirs -contains $_.DirectoryName }) {
  $text = [IO.File]::ReadAllText($file.FullName)
  if ($text.Contains('?v=dev')) { [IO.File]::WriteAllText($file.FullName, $text.Replace('?v=dev', "?v=$version"), $utf8) }
}
# Stop Jekyll from hiding the _framework folder.
New-Item -ItemType File (Join-Path $Output '.nojekyll') -Force | Out-Null

$size = (Get-ChildItem $Output -Recurse -File | Measure-Object Length -Sum).Sum / 1MB
Write-Host ("Site ready: {0} ({1:N1} MB, version {2})" -f $Output, $size, $version)
# The exported WebAssembly and the sentences on the Motion Lab pages are checked in Node.js. A local build works without it.
if (Get-Command node -ErrorAction SilentlyContinue) {
  node (Join-Path $PSScriptRoot 'tests/site.mjs') $root
  if ($LASTEXITCODE) { throw 'Site checks failed.' }
} else { Write-Host 'Node.js was not found, so the site checks were skipped.' }
