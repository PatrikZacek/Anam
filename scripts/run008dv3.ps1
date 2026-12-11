param([Parameter(Mandatory=$true)][ValidateSet('engineering','scientific')][string]$Mode,[Parameter(Mandatory=$true)][string]$OutputDirectory)
$ErrorActionPreference='Stop'
if(Test-Path -LiteralPath $OutputDirectory){throw 'Fresh output directory required'}
$count=if($Mode -eq 'engineering'){12}else{40}
function Verify-Freeze {
 if($Mode -ne 'scientific'){return}
 $freezePath='docs/Experiment-008-D2-v3-freeze.json'
 $freeze=Get-Content -LiteralPath $freezePath -Raw|ConvertFrom-Json
 if($freeze.status -ne 'PROSPECTIVE_FROZEN' -or $freeze.engineeringStatus -ne '008_D3_ENGINEERING_PASS'){throw 'Missing gate'}
 $commit=(git log -1 --format=%H -- $freezePath).Trim()
 if(-not $commit){throw 'No prospective commit'}
 git merge-base --is-ancestor $commit HEAD
 if($LASTEXITCODE){throw 'Freeze commit not ancestor'}
 if((git hash-object -- $freezePath).Trim() -ne (git rev-parse ($commit+':'+$freezePath)).Trim()){throw 'Freeze document changed'}
 foreach($entry in $freeze.inputs){if((Get-FileHash -LiteralPath $entry.path -Algorithm SHA256).Hash.ToLowerInvariant() -ne $entry.sha256){throw ('Frozen input changed '+$entry.path)}}
}
Verify-Freeze
[void][IO.Directory]::CreateDirectory([IO.Path]::GetFullPath($OutputDirectory))
$env:DOTNET_gcServer='0';$env:DOTNET_GCHeapHardLimit='0x10000000'
foreach($index in 0..($count-1)){
 Verify-Freeze
 foreach($condition in @('L','C','D','F','N','S')){
  foreach($phase in @('primary','replay')){
   $out=Join-Path $OutputDirectory "h$index-$condition-$phase"
   & "$PSScriptRoot/measure008dv3.ps1" -Report ($out+'.resources.json') -File dotnet -Arguments @('tools/Anam.Experiment008D3/bin/Debug/net10.0/Anam.Experiment008D3.dll',$Mode,"$index",$condition,$out) -TrackChildren
   $resource=Get-Content -LiteralPath ($out+'.resources.json') -Raw|ConvertFrom-Json
   if($resource.status -ne 'PASS' -or $resource.exitCode -ne 0){throw 'Worker/resource failure: preserve evidence and stop'}
   $case=Get-Content -LiteralPath (Join-Path $out 'results.json') -Raw|ConvertFrom-Json
   if($case.status -ne 'COMPLETE' -or $case.liveEpisodes -ne 160 -or $case.probes -ne 76 -or $case.exceptionEpisodes -ne 4){throw 'Incomplete case: stop'}
  }
  foreach($name in @('results.json','traces.jsonl.gz')){if((Get-FileHash (Join-Path $OutputDirectory "h$index-$condition-primary/$name")).Hash -ne (Get-FileHash (Join-Path $OutputDirectory "h$index-$condition-replay/$name")).Hash){throw 'Independent replay mismatch'}}
 }
 Write-Output "Verified $Mode history ${index}: six complete cases and exact replays"
}
Verify-Freeze

