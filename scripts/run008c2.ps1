param([Parameter(Mandatory=$true)][string]$OutputDirectory)
$ErrorActionPreference='Stop'
if(Test-Path -LiteralPath $OutputDirectory){throw 'Fresh scientific directory required'}
$freezePath='docs/Experiment-008-C2-freeze.json'
$freeze=Get-Content -LiteralPath $freezePath -Raw|ConvertFrom-Json
if($freeze.status -ne 'PROSPECTIVE_FROZEN' -or $freeze.engineeringStatus -ne 'ENGINEERING_PREFLIGHT_PASS'){throw 'Engineering/freeze gate missing'}
$freezeCommit=(git log -1 --format=%H -- $freezePath).Trim()
if(-not $freezeCommit){throw 'No prospective commit'}
git merge-base --is-ancestor $freezeCommit HEAD
if($LASTEXITCODE -ne 0){throw 'Freeze commit not in history'}
$diskBlob=(git hash-object -- $freezePath).Trim()
$committedBlob=(git rev-parse ($freezeCommit+':'+$freezePath)).Trim()
if($diskBlob -ne $committedBlob){throw 'Freeze document differs from commit'}
function Verify-FrozenInputs {
 foreach($entry in $freeze.inputs){$stream=[IO.File]::OpenRead([IO.Path]::GetFullPath($entry.path));try{$actual=[Convert]::ToHexString([Security.Cryptography.SHA256]::HashData($stream)).ToLowerInvariant()}finally{$stream.Dispose()};if($actual -ne $entry.sha256){throw ('Frozen input changed '+$entry.path)}}
}
Verify-FrozenInputs
[void][IO.Directory]::CreateDirectory([IO.Path]::GetFullPath($OutputDirectory))
$env:DOTNET_gcServer='0';$env:DOTNET_GCHeapHardLimit='0x10000000'
$progress=[IO.StreamWriter]::new([IO.File]::Open([IO.Path]::GetFullPath((Join-Path $OutputDirectory 'progress.jsonl')),[IO.FileMode]::CreateNew));$progress.AutoFlush=$true
try {
 foreach($history in 0..39){
  Verify-FrozenInputs
  foreach($condition in @('S0','SC','SSC','DATA','SHUFFLED','FSM')){
   foreach($phase in @('primary','replay')){
    $out=Join-Path $OutputDirectory "h$history-$condition-$phase"
    & "$PSScriptRoot/measure008c2.ps1" -Report ($out+'.resources.json') -File dotnet -Arguments @('tools/Anam.Experiment008C2/bin/Debug/net10.0/Anam.Experiment008C2.dll','scientific',"$history",$condition,$out)
    $r=Get-Content -LiteralPath ($out+'.resources.json') -Raw|ConvertFrom-Json
    $progress.WriteLine((@{history=$history;condition=$condition;phase=$phase;status=$r.status;exitCode=$r.exitCode;freezeCommit=$freezeCommit}|ConvertTo-Json -Compress))
    if($r.exitCode -ne 0 -or $r.status -ne 'PASS'){throw 'Study interrupted; preserve partial evidence, no replacement cases'}
   }
   foreach($name in @('results.json','traces.jsonl.gz')){$a=(Get-FileHash -LiteralPath (Join-Path $OutputDirectory "h$history-$condition-primary/$name")).Hash;$b=(Get-FileHash -LiteralPath (Join-Path $OutputDirectory "h$history-$condition-replay/$name")).Hash;if($a -ne $b){throw 'Replay mismatch; study stopped'}}
  }
  Write-Output "Completed registered history ${history}: six conditions and independent replays"
 }
 Verify-FrozenInputs
} finally {$progress.Dispose()}
