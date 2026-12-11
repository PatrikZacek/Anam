param([Parameter(Mandatory=$true)][string]$OutputDirectory)
$ErrorActionPreference='Stop'
if(Test-Path -LiteralPath $OutputDirectory){throw 'Fresh output directory required'}
[void][IO.Directory]::CreateDirectory([IO.Path]::GetFullPath($OutputDirectory))
$env:DOTNET_gcServer='0';$env:DOTNET_GCHeapHardLimit='0x10000000'
foreach($history in 0..3){
 foreach($phase in @('primary','replay')){
  $out=Join-Path $OutputDirectory "h$history-$phase"
  & "$PSScriptRoot/measure-experiment008b.ps1" -Report ($out+'.resources.json') -File dotnet -Arguments @('tests/Anam.DiagnosticBudget.Tests/bin/Debug/net10.0/Anam.DiagnosticBudget.Tests.dll','cases',$out,'200000',"$history")
  $r=Get-Content -LiteralPath ($out+'.resources.json') -Raw|ConvertFrom-Json
  if($r.status -ne 'PASS' -or $r.exitCode -ne 0){throw "Blocked $history $phase"}
  Write-Output "Completed history $history $phase; process-sum $($r.sumPeakSampledBytes) bytes"
 }
}
