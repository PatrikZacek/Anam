# Experiment 008-C — reproduce the failed engineering gate

Run from `D:\02_DEV\GIT\Anam` on branch `experiment/008c-context-dependent-learning`, using .NET SDK 10, Node.js and PowerShell. No model service, GPU or external API is used. There is no C2 execution command because **C1_FAIL; C2_NOT_RUN**.

All evidence directories and reports must be new. The new test project is built explicitly; the historical solution remains unchanged. Source hashes and binary hashes are in Experiment-008-C1-source-manifest.json; the gzip JSONL source bundle stores exact bytes as contentBase64. Historical freeze hashes must not be rewritten to bypass a mismatch.

```powershell
Set-Location D:\02_DEV\GIT\Anam
$run = 'results/008c-reproduction-new'
if (Test-Path -LiteralPath $run) { throw 'Use a new evidence directory' }
New-Item -ItemType Directory -Path $run | Out-Null
dotnet restore tests/Anam.ContextLearning.Tests --configfile NuGet.Config
./scripts/measure-experiment008b.ps1 -Report "$run/build.resources.json" -File dotnet -Arguments @('build','tests/Anam.ContextLearning.Tests','--no-restore','--nologo','-v:q','-p:UseSharedCompilation=false','-m:1') -LimitMiB 2048 -TrackChildren

$env:DOTNET_gcServer = '0'
$env:DOTNET_GCHeapHardLimit = '0x10000000'
./scripts/measure-experiment008b.ps1 -Report "$run/mechanics.resources.json" -File dotnet -Arguments @('tests/Anam.ContextLearning.Tests/bin/Debug/net10.0/Anam.ContextLearning.Tests.dll',"$run/mechanics")
./scripts/measure-experiment008b.ps1 -Report "$run/mechanics-replay.resources.json" -File dotnet -Arguments @('tests/Anam.ContextLearning.Tests/bin/Debug/net10.0/Anam.ContextLearning.Tests.dll',"$run/mechanics-replay")
```

Run each following gate command separately, because the expected nonzero exit can end the calling script. A resource-monitor status PASS with worker exitCode 1 is expected: the worker deliberately reports the measured whole-case audit-limit failure. It is not a successful engineering gate.

```powershell
./scripts/measure-experiment008b.ps1 -Report "$run/gate.resources.json" -File dotnet -Arguments @('tests/Anam.ContextLearning.Tests/bin/Debug/net10.0/Anam.ContextLearning.Tests.dll','budget',"$run/gate")
```

```powershell
./scripts/measure-experiment008b.ps1 -Report "$run/gate-replay.resources.json" -File dotnet -Arguments @('tests/Anam.ContextLearning.Tests/bin/Debug/net10.0/Anam.ContextLearning.Tests.dll','budget',"$run/gate-replay")
```

Expected: seven mechanics groups pass; feasibility stops at F-endpoint with 5,169 deliveries, 73,600 instructions and 100,451 audit records. Both gate progress streams and result JSON should match exactly within the same source/path/build configuration. Exception stack paths in JSON can differ if the source is built at a different absolute path. Resource sidecars are nondeterministic and excluded from replay identity.

```powershell
Get-FileHash "$run/mechanics/traces.jsonl.gz","$run/mechanics-replay/traces.jsonl.gz"
Get-FileHash "$run/gate/results.json","$run/gate-replay/results.json"
Get-FileHash "$run/gate/progress.jsonl","$run/gate-replay/progress.jsonl"
```

Historical compatibility checks, without rerunning scientific matrices:

```powershell
dotnet restore Anam.sln --configfile NuGet.Config
./scripts/measure-experiment008b.ps1 -Report "$run/build-history.resources.json" -File dotnet -Arguments @('build','Anam.sln','--no-restore','--nologo','-v:q','-p:UseSharedCompilation=false','-m:1') -LimitMiB 2048 -TrackChildren
./scripts/measure-experiment008b.ps1 -Report "$run/008a.resources.json" -File dotnet -Arguments @('tests/Anam.LocalPlasticity.Tests/bin/Debug/net10.0/Anam.LocalPlasticity.Tests.dll',"$run/008a")
./scripts/measure-experiment008b.ps1 -Report "$run/008b.resources.json" -File dotnet -Arguments @('tests/Anam.SequenceLearning.Tests/bin/Debug/net10.0/Anam.SequenceLearning.Tests.dll',"$run/008b")
./scripts/measure-experiment008b.ps1 -Report "$run/build-history-runner.resources.json" -File dotnet -Arguments @('build','tests/Anam.HistoricalReplay','--nologo','-v:q','-p:UseSharedCompilation=false','-m:1') -LimitMiB 2048 -TrackChildren
foreach ($group in @('AnamTests','CoreTests','Experiment003Tests','Experiment003BTests','Experiment004Tests','Experiment004TeacherTests','Experiment005Tests','Experiment007BTests','Experiment007CTests')) {
  ./scripts/measure-experiment008b.ps1 -Report "$run/$group.resources.json" -File dotnet -Arguments @('tests/Anam.HistoricalReplay/bin/Debug/net10.0/Anam.HistoricalReplay.dll',$group)
}
```

Reproduce the additive historical build-resource correction without touching the old report:

```powershell
node scripts/resources008c.cjs results/experiment-008-b-validation "$run/008b-build-correction.json"
```

The corrected measured maximum is 521,367,552 bytes. Empty or invalid sidecar selections yield NOT_MEASURED/null, never a successful zero or nonfinite estimate. The helper does not recover missing historical raw sidecars; the delivered engineering resource document preserves their metadata and provenance.

Engineering evidence is in `results/experiment-008-c1`, including initial mechanics, lower-bound workload, completed failing gate, independent replays, build/runtime sidecars and regression stdout. Durable documentation copies include results, traces, source bundle, preservation checks and resource records. The finalization resource sidecar is separate because a monitor cannot include its own completed measurement in its running worker's output. `finalize008c.cjs` is a one-time packaging command with exclusive-create semantics, not a command to overwrite published evidence.
