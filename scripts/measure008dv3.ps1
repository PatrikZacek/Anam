param([Parameter(Mandatory=$true)][string]$Report,[Parameter(Mandatory=$true)][string]$File,[Parameter(Mandatory=$true)][string[]]$Arguments,[int]$Seconds=180,[int]$LimitMiB=512,[switch]$TrackChildren)
$ErrorActionPreference='Stop'
. "$PSScriptRoot/process-identity008dv3.ps1"
if(Test-Path -LiteralPath $Report){throw 'Refusing report overwrite'}
$timer=[Diagnostics.Stopwatch]::StartNew();$self=[Diagnostics.Process]::GetCurrentProcess();$selfBirth=Convert-ProcessBirthTicks $self.StartTime;$selfKey=Get-ProcessGenerationKey $self.Id $selfBirth;$selfCpu=$self.TotalProcessorTime.TotalMilliseconds
$known=@{};$peaks=@{};$cpu=@{};$identities=@{};$exclusions=@{};$samples=0;$sampledPeak=0L;$conservativePeak=0L;$maxGap=0.0;$last=0.0;$worker=$null;$status='PASS';$errorText=$null;$workerExit=$null
function Stop-OwnedGenerations {
 # Never call Kill(true) on a PID-only inferred process tree. Open and revalidate each exact generation.
 foreach($entry in @($known.Values|Sort-Object BirthTicks -Descending)){
  $p=Open-MatchingProcessGeneration $entry.Id $entry.BirthTicks
  if($null -ne $p){try{if(-not $p.HasExited){$p.Kill()}}finally{$p.Dispose()}}
 }
}
try {
 $info=[Diagnostics.ProcessStartInfo]::new($File);$info.UseShellExecute=$false;$info.CreateNoWindow=$true;$info.RedirectStandardOutput=$true;$info.RedirectStandardError=$true
 foreach($argument in $Arguments){$info.ArgumentList.Add($argument)}
 $worker=[Diagnostics.Process]::Start($info);$birth=Convert-ProcessBirthTicks $worker.StartTime;$rootKey=Get-ProcessGenerationKey $worker.Id $birth
 $known[$rootKey]=[pscustomobject]@{Id=$worker.Id;BirthTicks=$birth;ParentId=$self.Id;Name=$worker.ProcessName}
 $stdout=[IO.File]::Open([IO.Path]::GetFullPath($Report+'.stdout.txt'),[IO.FileMode]::CreateNew);$stderr=[IO.File]::Open([IO.Path]::GetFullPath($Report+'.stderr.txt'),[IO.FileMode]::CreateNew)
 $outCopy=$worker.StandardOutput.BaseStream.CopyToAsync($stdout);$errCopy=$worker.StandardError.BaseStream.CopyToAsync($stderr)
 do {
  if($TrackChildren){
   $rows=@(Get-CimInstance Win32_Process|ForEach-Object {if($null -eq $_.CreationDate){throw 'Missing process creation time'};[pscustomobject]@{Id=[int]$_.ProcessId;ParentId=[int]$_.ParentProcessId;BirthTicks=(Convert-ProcessBirthTicks $_.CreationDate);Name=$_.Name}})
   $selection=Select-OwnedProcessGenerations $rows $known
   foreach($entry in $selection.Selected){$key=Get-ProcessGenerationKey $entry.Id $entry.BirthTicks;$known[$key]=$entry}
   foreach($entry in $selection.Rejected){$key=Get-ProcessGenerationKey $entry.Id $entry.BirthTicks;$exclusions[$key]=$entry}
   if($known.Count -gt 256 -or $exclusions.Count -gt 4096){throw 'Bounded monitor identity capacity exceeded'}
  }
  $self.Refresh();$sum=$self.WorkingSet64;$alive=0
  $peaks[$selfKey]=[Math]::Max([long]$peaks[$selfKey],$self.WorkingSet64);$cpu[$selfKey]=$self.TotalProcessorTime.TotalMilliseconds-$selfCpu;$identities[$selfKey]=@{Id=$self.Id;BirthTicks=$selfBirth;Name=$self.ProcessName;Role='orchestrator/watchdog'}
  foreach($entry in @($known.Values)){
   $p=Open-MatchingProcessGeneration $entry.Id $entry.BirthTicks
   if($null -eq $p){continue}
   try {
    $p.Refresh();if($p.HasExited){continue};$alive++;$key=Get-ProcessGenerationKey $entry.Id $entry.BirthTicks
    $sum+=$p.WorkingSet64;$peaks[$key]=[Math]::Max([long]$peaks[$key],$p.WorkingSet64);$cpu[$key]=$p.TotalProcessorTime.TotalMilliseconds;$identities[$key]=@{Id=$entry.Id;BirthTicks=$entry.BirthTicks;ParentId=$entry.ParentId;Name=$entry.Name;Role=if($key -eq $rootKey){'worker'}else{'verified descendant'}}
   } catch [InvalidOperationException] { } finally {$p.Dispose()}
  }
  $sampledPeak=[Math]::Max($sampledPeak,$sum);$conservativePeak=[Math]::Max($conservativePeak,$sum-$self.WorkingSet64+$self.PeakWorkingSet64)
  $now=$timer.Elapsed.TotalMilliseconds;if($samples -gt 0){$maxGap=[Math]::Max($maxGap,$now-$last)};$last=$now;$samples++
  if($conservativePeak -gt $LimitMiB*1MB){$status='RESOURCE_LIMIT_EXCEEDED';Stop-OwnedGenerations;break}
  if($timer.Elapsed.TotalSeconds -gt $Seconds){$status='TIME_LIMIT_EXCEEDED';Stop-OwnedGenerations;break}
  if($worker.HasExited -and $alive -eq 0){break}
  Start-Sleep -Milliseconds 25
 } while($true)
 $worker.WaitForExit();$workerExit=$worker.ExitCode
}catch{$status='RESOURCE_MONITORING_BLOCKED';$errorText=$_.ToString();Stop-OwnedGenerations;if($worker){$worker.WaitForExit();$workerExit=$worker.ExitCode}}
if($outCopy){[void]$outCopy.GetAwaiter().GetResult();[void]$errCopy.GetAwaiter().GetResult();$stdout.Dispose();$stderr.Dispose()}
$workerCpu=$null;try{if($worker){$workerCpu=$worker.TotalProcessorTime.TotalMilliseconds}}catch{}
$record=[ordered]@{monitorVersion='008D-v3-PID-BIRTH';status=$status;exitCode=$workerExit;workerCpuMs=$workerCpu;sampledProcessCpuMs=$cpu;processIdentities=$identities;processPeakSampledBytes=$peaks;excludedStaleParentGenerations=@($exclusions.Values);sumPeakSampledBytes=$sampledPeak;conservativeSumWithWatchdogLifetimePeakBytes=$conservativePeak;watchdogLifetimePeakBytes=$self.PeakWorkingSet64;samples=$samples;samplePeriodMs=25;maximumObservedGapMs=$maxGap;seconds=$timer.Elapsed.TotalSeconds;limitMiB=$LimitMiB;trackChildren=[bool]$TrackChildren;file=$File;arguments=$Arguments;error=$errorText;limitation='Sampled working-set sum, not OS hard cap. PID plus UTC birth time normalized to CIM microseconds. Previously observed orphan generations remain tracked; unobserved short-lived process generations can be missed between samples.'}
$stream=[IO.File]::Open([IO.Path]::GetFullPath($Report),[IO.FileMode]::CreateNew);$writer=[IO.StreamWriter]::new($stream);$writer.Write(($record|ConvertTo-Json -Depth 10));$writer.Dispose();if($worker){$worker.Dispose()}
if($status -ne 'PASS' -or $workerExit -ne 0){exit 1}
