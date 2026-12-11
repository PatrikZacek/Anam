param([Parameter(Mandatory=$true)][string]$Report,[Parameter(Mandatory=$true)][string]$File,[Parameter(Mandatory=$true)][string[]]$Arguments,[int]$Seconds=180,[int]$LimitMiB=512,[switch]$TrackChildren)
$ErrorActionPreference='Stop'
if(Test-Path -LiteralPath $Report){throw 'Refusing report overwrite.'}
$start=[Diagnostics.Stopwatch]::StartNew();$self=[Diagnostics.Process]::GetCurrentProcess();$peaks=@{};$sumPeak=0L;$samples=0;$cpuPeaks=@{};$selfCpuStart=$self.TotalProcessorTime.TotalMilliseconds;$gap=0.0;$last=0.0;$status='PASS';$worker=$null;$conservativePeak=0L
try {
 $info=[Diagnostics.ProcessStartInfo]::new($File);$info.UseShellExecute=$false;$info.CreateNoWindow=$true;$info.RedirectStandardOutput=$true;$info.RedirectStandardError=$true
 foreach($argument in $Arguments){$info.ArgumentList.Add($argument)}
 $worker=[Diagnostics.Process]::Start($info)
 $stdout=[IO.File]::Open([IO.Path]::GetFullPath($Report+'.stdout.txt'),[IO.FileMode]::CreateNew);$stderr=[IO.File]::Open([IO.Path]::GetFullPath($Report+'.stderr.txt'),[IO.FileMode]::CreateNew)
 $outCopy=$worker.StandardOutput.BaseStream.CopyToAsync($stdout);$errCopy=$worker.StandardError.BaseStream.CopyToAsync($stderr)
 while(-not $worker.HasExited){
  $processes=@($self,$worker)
  if($TrackChildren){
   $all=Get-CimInstance Win32_Process; $ids=@([int]$worker.Id)
   do {$new=@($all | Where-Object {$_.ParentProcessId -in $ids -and $_.ProcessId -notin $ids} | ForEach-Object {[int]$_.ProcessId});$ids+=$new}while($new.Count -gt 0)
   foreach($idValue in $ids){if($idValue -ne $worker.Id){$p=Get-Process -Id $idValue -ErrorAction SilentlyContinue;if($p){$processes+=$p}}}
  }
  $sum=0L
  foreach($p in $processes){$p.Refresh();if($p.HasExited){continue};$ws=$p.WorkingSet64;$sum+=$ws;$key="$($p.Id):$($p.ProcessName)";if(-not $peaks.ContainsKey($key)){$peaks[$key]=0L};$peaks[$key]=[Math]::Max($peaks[$key],$ws);$cpuPeaks[$key]=$p.TotalProcessorTime.TotalMilliseconds-$(if($p.Id -eq $self.Id){$selfCpuStart}else{0})}
  $sumPeak=[Math]::Max($sumPeak,$sum);$conservativePeak=[Math]::Max($conservativePeak,$sum-$self.WorkingSet64+$self.PeakWorkingSet64);$now=$start.Elapsed.TotalMilliseconds;if($samples -gt 0){$gap=[Math]::Max($gap,$now-$last)};$last=$now;$samples++
  if($conservativePeak -gt $LimitMiB*1MB){$status='RESOURCE_LIMIT_EXCEEDED';$worker.Kill($true);break}
  if($start.Elapsed.TotalSeconds -gt $Seconds){$status='TIME_LIMIT_EXCEEDED';$worker.Kill($true);break}
  Start-Sleep -Milliseconds 25
 }
 $worker.WaitForExit()
}catch{$status='RESOURCE_MONITORING_BLOCKED';if($worker -and -not $worker.HasExited){$worker.Kill($true);$worker.WaitForExit()};$errorText=$_.ToString()}
if($outCopy){[void]$outCopy.GetAwaiter().GetResult();[void]$errCopy.GetAwaiter().GetResult();$stdout.Dispose();$stderr.Dispose()}
$workerCpuMs=$null;try{if($worker){$workerCpuMs=$worker.TotalProcessorTime.TotalMilliseconds}}catch{}
$record=[ordered]@{workerCpuMs=$workerCpuMs;sampledProcessCpuMs=$cpuPeaks;status=$status;exitCode=if($worker){$worker.ExitCode}else{$null};samplePeriodMs=25;maximumObservedGapMs=$gap;samples=$samples;processPeakSampledBytes=$peaks;sumPeakSampledBytes=$sumPeak;conservativeSumWithWatchdogLifetimePeakBytes=$conservativePeak;watchdogLifetimePeakBytes=$self.PeakWorkingSet64;seconds=$start.Elapsed.TotalSeconds;limitMiB=$LimitMiB;trackChildren=[bool]$TrackChildren;file=$File;arguments=$Arguments;error=$errorText;CLR=@{DOTNET_gcServer=$env:DOTNET_gcServer;DOTNET_GCHeapHardLimit=$env:DOTNET_GCHeapHardLimit;DOTNET_GCConserveMemory=$env:DOTNET_GCConserveMemory};limitation='Conservative sampled working-set sum; not an OS-enforced hard allocation cap.'}
$stream=[IO.File]::Open([IO.Path]::GetFullPath($Report),[IO.FileMode]::CreateNew);$writer=[IO.StreamWriter]::new($stream);$writer.Write(($record|ConvertTo-Json -Depth 8));$writer.Dispose()
if($status -ne 'PASS' -or $worker.ExitCode -ne 0){exit 1}

$worker.Dispose()
