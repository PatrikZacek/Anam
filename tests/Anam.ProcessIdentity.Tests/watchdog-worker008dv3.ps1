param([ValidateSet('parent','child','allocate','wait')][string]$Mode='parent')
$ErrorActionPreference='Stop'
if($Mode -eq 'allocate'){$memory=[byte[]]::new(180MB);for($i=0;$i -lt $memory.Length;$i+=4096){$memory[$i]=1};Start-Sleep -Seconds 4;[GC]::KeepAlive($memory);exit}
if($Mode -eq 'child'){Start-Sleep -Seconds 2;exit}
if($Mode -eq 'wait'){Start-Sleep -Seconds 5;exit}
$info=[Diagnostics.ProcessStartInfo]::new((Get-Process -Id $PID).Path);$info.UseShellExecute=$false;$info.CreateNoWindow=$true
foreach($argValue in @('-NoProfile','-File',$PSCommandPath,'-Mode','child')){$info.ArgumentList.Add($argValue)}
$child=[Diagnostics.Process]::Start($info);Write-Output "Owned child PID=$($child.Id)";$child.WaitForExit();$child.Dispose()
