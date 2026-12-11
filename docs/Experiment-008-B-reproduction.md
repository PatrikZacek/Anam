# Experiment 008-B — reproduction

Run from the repository root with .NET SDK 10.0.302, Node.js and PowerShell. Every output directory and resource report must be new. No model service is needed. The frozen protocol and exact schedules are in Experiment-008-B-preregistration.md and Experiment-008-B-registered-schedules.json. The original 008-B proposal is retained as a historical, pre-execution document.

```powershell
dotnet restore Anam.sln --configfile NuGet.Config
./scripts/measure-experiment008b.ps1 -Report results/008b-build-new.resources.json -File dotnet -Arguments @('build','Anam.sln','--no-restore','--nologo','-v:q','-p:UseSharedCompilation=false','-m:1') -LimitMiB 2048 -TrackChildren

$env:DOTNET_gcServer='0'
$env:DOTNET_GCHeapHardLimit='0x10000000'
./scripts/measure-experiment008b.ps1 -Report results/008b-preflight-new.resources.json -File dotnet -Arguments @('tests/Anam.SequenceLearning.Tests/bin/Debug/net10.0/Anam.SequenceLearning.Tests.dll','results/008b-preflight-new')
./scripts/measure-experiment008b.ps1 -Report results/008b-statistics-new.resources.json -File node -Arguments @('scripts/test-statistics008b.cjs')

# Full fixed matrix: 40 histories, primary plus independent-process replay.
./scripts/run-experiment008b.ps1 -OutputDirectory results/008b-new

# Frozen read-only analysis, also measured together with its outer watchdog.
./scripts/measure-experiment008b.ps1 -Report results/008b-analysis-new.resources.json -File node -Arguments @('scripts/analyze-experiment008b.cjs','results/008b-new','results/008b-analysis-new')
```

The full matrix writes 80 compressed JSONL traces, approximately 20 MB each. Keep enough disk space for both independent executions; a combined primary trace duplicates primary bytes if exported. Compression and hashing are streamed. Do not decompress the complete matrix into memory.

The matrix script first verifies every frozen source/specification hash. Do not rewrite the freeze to bypass a mismatch. A changed implementation requires a separately versioned protocol and evidence directory. Reproduction does not create additional independent scientific histories.

For one already registered history in a fresh process:

```powershell
./scripts/measure-experiment008b.ps1 -Report results/008b-seed-new.resources.json -File dotnet -Arguments @('tools/Anam.Experiment008B/bin/Debug/net10.0/Anam.Experiment008B.dll','seed','800100','results/008b-seed-new')
```

For the unchanged 008-A engineering regression:

```powershell
./scripts/measure-experiment008b.ps1 -Report results/008a-regression-new.resources.json -File dotnet -Arguments @('tests/Anam.LocalPlasticity.Tests/bin/Debug/net10.0/Anam.LocalPlasticity.Tests.dll','results/008a-regression-new')
```

Its decompressed trace should retain SHA-256 `30b0be1abbde9f5206cd6d4d2d6fa5b15f75fc5c128a18c0dc49ccbe8528fe1b`. The scientific analysis compares compressed seed trace hashes and complete result hashes across independent executions. CPU/memory sidecars are excluded from deterministic replay identity.

On restricted hosts, process-local APPDATA and DOTNET_CLI_HOME may point to writable workspace directories for offline NuGet configuration. This is not a global setting change. Compilation monitoring through Windows CIM may require read access outside a sandbox; unavailable monitoring must be recorded as blocked rather than silently skipped.
