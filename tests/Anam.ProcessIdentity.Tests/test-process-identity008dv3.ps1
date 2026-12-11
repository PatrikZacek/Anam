param([Parameter(Mandatory=$true)][string]$Output)
$ErrorActionPreference='Stop';. "$PSScriptRoot/../../scripts/process-identity008dv3.ps1"
if(Test-Path $Output){throw 'Fresh output required'}
$checks=[Collections.Generic.List[string]]::new()
function Check($ok,$name){if(-not $ok){throw $name};$checks.Add($name)}
function Row([int]$id,[int]$parent,[long]$born){return [pscustomobject]@{Id=$id;ParentId=$parent;BirthTicks=$born;Name='fixture'}}
$root=Row 100 1 1000;$child=Row 101 100 1100;$known=@{'100:1000'=$root}
$selected=Select-OwnedProcessGenerations @($root,$child,(Row 102 101 1200),(Row 90 101 500),(Row 91 90 600)) $known
Check (($selected.Selected.Count -eq 3) -and ($selected.Rejected.Count -eq 1)) 'Reject stale parent chain but retain true grandchild'
Check (-not ($selected.Selected.Id -contains 90) -and -not ($selected.Selected.Id -contains 91)) 'Stale descendants excluded transitively'
$r=Select-OwnedProcessGenerations @((Row 100 1 2000),(Row 102 100 2100)) $known
Check ($r.Selected.Count -eq 0) 'Reused root PID not adopted'
$known['101:1100']=$child
$r=Select-OwnedProcessGenerations @($child,(Row 102 101 1200),(Row 100 1 2000)) $known
Check ($r.Selected.Count -eq 2) 'Previously observed orphan remains owned without adopting reused parent'
$r=Select-OwnedProcessGenerations @($root,(Row 101 100 1500)) $known
Check (($r.Selected|Where-Object Id -eq 101).BirthTicks -eq 1500) 'New legitimate child generation gets distinct identity'
Check ((Get-ProcessGenerationKey 101 1100) -ne (Get-ProcessGenerationKey 101 1500)) 'CPU and memory identities cannot merge PID generations'
$self=[Diagnostics.Process]::GetCurrentProcess();$birth=Convert-ProcessBirthTicks $self.StartTime
$p=Open-MatchingProcessGeneration $self.Id $birth;Check ($null -ne $p) 'Live generation opens';$p.Dispose()
Check ($null -eq (Open-MatchingProcessGeneration $self.Id ($birth-10))) 'Live PID with wrong birth rejected before use or kill'
$os=Get-CimInstance Win32_Process -Filter "ProcessId=$($self.Id)"
Check ((Convert-ProcessBirthTicks $os.CreationDate) -eq $birth) 'CIM and managed creation-time normalization agree'
$incident=Get-Content "$PSScriptRoot/../../docs/Experiment-008-D2-v2-process-attribution.json" -Raw|ConvertFrom-Json
$started=Convert-ProcessBirthTicks ([datetime]$incident.workerTraceCreationUtc)
$old=@($incident.stillPresentProcesses|ForEach-Object {Row $_.ProcessId $_.ParentProcessId (Convert-ProcessBirthTicks ([datetime]$_.CreationTimeUtc))})
$root=Row 15632 1 ($started-10000);$console=Row 33076 15632 $started;$k=@{};$k[(Get-ProcessGenerationKey $root.Id $root.BirthTicks)]=$root
$r=Select-OwnedProcessGenerations (@($root,$console)+$old) $k
Check ($r.Selected.Count -eq 2) 'Actual v2 stale Outlook SnippingTool WebView process graph rejected'
@{status='PASS';checks=$checks;historicalFixture='Actual v2 process attribution snapshot; synthetic fresh worker/conhost generations'}|ConvertTo-Json -Depth 6|Set-Content -LiteralPath $Output
