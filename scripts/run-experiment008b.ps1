param([Parameter(Mandatory=$true)][string]$OutputDirectory)
$ErrorActionPreference='Stop'
$root=Split-Path $PSScriptRoot -Parent
$out=[IO.Path]::GetFullPath($OutputDirectory)
if(Test-Path -LiteralPath $out){throw 'Refusing existing study directory.'}
[IO.Directory]::CreateDirectory($out)|Out-Null
$freeze=Get-Content -LiteralPath (Join-Path $root 'docs/Experiment-008-B-freeze.json') -Raw | ConvertFrom-Json
foreach($file in $freeze.sources){$stream=[IO.File]::OpenRead((Join-Path $root $file.path));try{$digest=[Convert]::ToHexString([Security.Cryptography.SHA256]::HashData($stream)).ToLowerInvariant()}finally{$stream.Dispose()};if($digest -ne $file.sha256){throw "Frozen dependency changed: $($file.path)"}}
$env:DOTNET_gcServer='0';$env:DOTNET_GCHeapHardLimit='0x10000000'
$worker=Join-Path $root 'tools/Anam.Experiment008B/bin/Debug/net10.0/Anam.Experiment008B.dll'
$progress=[IO.StreamWriter]::new([IO.File]::Open((Join-Path $out 'progress.jsonl'),[IO.FileMode]::CreateNew));$progress.AutoFlush=$true
try {
 foreach($seed in 800100..800139){
  foreach($phase in @('primary','replay')){
   $destination=Join-Path $out "$seed-$phase"
   & (Join-Path $PSScriptRoot 'measure-experiment008b.ps1') -Report ($destination+'.resources.json') -File dotnet -Arguments @($worker,'seed',"$seed",$destination)
   $resource=Get-Content -LiteralPath ($destination+'.resources.json') -Raw|ConvertFrom-Json
   $record=@{seed=$seed;phase=$phase;status=$resource.status;exitCode=$resource.exitCode;sumPeakBytes=$resource.sumPeakSampledBytes;seconds=$resource.seconds}
   $line=$record|ConvertTo-Json -Compress;$progress.WriteLine($line);Write-Output $line
   if($resource.status -ne 'PASS' -or $resource.exitCode -ne 0){throw "Study stopped at $seed $phase; no replacement or retry."}
  }
 }
} finally {$progress.Dispose()}
