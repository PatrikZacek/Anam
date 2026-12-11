param([Parameter(Mandatory=$true)][string]$OutputDirectory,[string]$Assembly = "tests/Anam.LocalPlasticity.Tests/bin/Debug/net10.0/Anam.LocalPlasticity.Tests.dll")
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
$out = [IO.Path]::GetFullPath($OutputDirectory)
if (Test-Path -LiteralPath $out) { throw 'Refusing to overwrite an existing output directory.' }
$assemblyPath = Join-Path $root $Assembly
$env:DOTNET_gcServer = '0'
$env:DOTNET_GCHeapHardLimit = '0x10000000'
$start = [Diagnostics.Stopwatch]::StartNew()
$self = [Diagnostics.Process]::GetCurrentProcess()
$info=[Diagnostics.ProcessStartInfo]::new('dotnet');$info.UseShellExecute=$false;$info.CreateNoWindow=$true;$info.ArgumentList.Add($assemblyPath);$info.ArgumentList.Add($out)
$worker=[Diagnostics.Process]::Start($info)
$peakWorker=0L; $peakMonitor=0L; $peakSum=0L; $samples=0; $status='PASS'; $last=0.0; $maxGap=0.0
try {
  while (-not $worker.HasExited) {
    $worker.Refresh(); $self.Refresh()
    $ws=$worker.WorkingSet64; $ms=$self.WorkingSet64; $sum=$ws+$ms
    $peakWorker=[Math]::Max($peakWorker,$ws);$peakMonitor=[Math]::Max($peakMonitor,$ms);$peakSum=[Math]::Max($peakSum,$sum)
    $now=$start.Elapsed.TotalMilliseconds; if($samples -gt 0){$maxGap=[Math]::Max($maxGap,$now-$last)}; $last=$now;$samples++
    if($sum -gt 536870912){$status='RESOURCE_LIMIT_EXCEEDED';$worker.Kill($true);break}
    if($start.Elapsed.TotalSeconds -gt 180){$status='TIME_LIMIT_EXCEEDED';$worker.Kill($true);break}
    Start-Sleep -Milliseconds 25
  }
  $worker.WaitForExit()
} catch {
  $status='RESOURCE_MONITORING_BLOCKED'
  if(-not $worker.HasExited){$worker.Kill($true);$worker.WaitForExit()}
} finally {
  $report=[ordered]@{status=$status;samplingPeriodMs=25;maximumObservedGapMs=$maxGap;samples=$samples;workerPeakSampledBytes=$peakWorker;watchdogPeakSampledBytes=$peakMonitor;sumPeakSampledBytes=$peakSum;elapsedSeconds=$start.Elapsed.TotalSeconds;exitCode=$worker.ExitCode;CLR=@{DOTNET_gcServer='0';DOTNET_GCHeapHardLimit='0x10000000'};scope='worker plus outer PowerShell watchdog; worker spawns no children';limitation='sampled working-set sum, not an OS-enforced hard allocation cap'}
  $json=$report | ConvertTo-Json -Depth 5
  $reportPath=$out+'.resources.json'
  $stream=[IO.File]::Open($reportPath,[IO.FileMode]::CreateNew);$sw=[IO.StreamWriter]::new($stream);$sw.Write($json);$sw.Dispose()
  $json
}
if($status -ne 'PASS' -or $worker.ExitCode -ne 0){exit 1}
