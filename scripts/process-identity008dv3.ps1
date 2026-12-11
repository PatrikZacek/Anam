# Pure topology selection, shared by the monitor and deterministic adversarial fixtures.
function Convert-ProcessBirthTicks([datetime]$Value) {
 $ticks=$Value.ToUniversalTime().Ticks
 # Win32_Process CreationDate has microsecond precision. Never convert these large integers to floating point.
 return [long]($ticks-($ticks%10))
}
function Get-ProcessGenerationKey([int]$ProcessId,[long]$BirthTicks) { return "${ProcessId}:${BirthTicks}" }
function Select-OwnedProcessGenerations($Rows,$Known) {
 $selected=@{};$rejected=@{};$changed=$true
 foreach($row in $Rows){$key=Get-ProcessGenerationKey $row.Id $row.BirthTicks;if($Known.ContainsKey($key)){$selected[$key]=$row}}
 while($changed){
  $changed=$false
  foreach($row in $Rows){
   $key=Get-ProcessGenerationKey $row.Id $row.BirthTicks
   if($selected.ContainsKey($key)){continue}
   foreach($parent in @($selected.Values)){
    if($row.ParentId -ne $parent.Id){continue}
    if($row.BirthTicks -lt $parent.BirthTicks){$rejected[$key]=[pscustomobject]@{Id=$row.Id;BirthTicks=$row.BirthTicks;ParentId=$row.ParentId;ParentBirthTicks=$parent.BirthTicks;Reason='Child predates current parent generation'};continue}
    $selected[$key]=$row;$changed=$true;break
   }
  }
 }
 return [pscustomobject]@{Selected=@($selected.Values);Rejected=@($rejected.Values)}
}
function Open-MatchingProcessGeneration([int]$ProcessId,[long]$BirthTicks) {
 try {$p=[Diagnostics.Process]::GetProcessById($ProcessId);[void]$p.Handle;if($p.HasExited -or (Convert-ProcessBirthTicks $p.StartTime) -ne $BirthTicks){$p.Dispose();return $null};return $p}
 catch [ArgumentException] { return $null }
 catch [InvalidOperationException] { return $null }
}

