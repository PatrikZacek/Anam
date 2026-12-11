# Experiment 008-C1B reproduction

Engineering only; no C2 command is provided. Use PowerShell, .NET SDK 10 and Node.js in `D:\02_DEV\GIT\Anam`, branch `experiment/008c1b-diagnostic-budget`. Every destination must be new. No model API, Ollama or GPU is involved. All original tracked and untracked C1 files are retained.

```powershell
$run = 'results/008c1b-reproduction-new'
if(Test-Path -LiteralPath $run){throw 'Choose a new destination'}
New-Item -ItemType Directory -Path $run | Out-Null
dotnet restore tests/Anam.DiagnosticBudget.Tests --configfile NuGet.Config
./scripts/measure-experiment008b.ps1 -Report "$run/build.resources.json" -File dotnet -Arguments @('build','tests/Anam.DiagnosticBudget.Tests','--no-restore','--nologo','-v:q','-p:UseSharedCompilation=false','-m:1') -LimitMiB 2048 -TrackChildren
$env:DOTNET_gcServer='0'
$env:DOTNET_GCHeapHardLimit='0x10000000'
./scripts/measure-experiment008b.ps1 -Report "$run/fixtures.resources.json" -File dotnet -Arguments @('tests/Anam.DiagnosticBudget.Tests/bin/Debug/net10.0/Anam.DiagnosticBudget.Tests.dll','fixtures',"$run/fixtures")
./scripts/measure-experiment008b.ps1 -Report "$run/fixtures-replay.resources.json" -File dotnet -Arguments @('tests/Anam.DiagnosticBudget.Tests/bin/Debug/net10.0/Anam.DiagnosticBudget.Tests.dll','fixtures',"$run/fixtures-replay")
./scripts/run008c1b.ps1 -OutputDirectory "$run/d200k"
```

The script runs four development histories, five whole VM cases each, primary and independent replay. Each invocation has its own resource sidecar; the calling PowerShell process acts as both orchestrator and watchdog. No case crosses a process boundary. Expected: each case completes 40 live opportunities and 288 probes, and charges its 32 detached control exposures as well. Exact category totals depend on representation/history; compare result and trace hashes for the matched independent processes, excluding resource sidecars.

For a single independently executed engineering history:

```powershell
./scripts/measure-experiment008b.ps1 -Report "$run/h0.resources.json" -File dotnet -Arguments @('tests/Anam.DiagnosticBudget.Tests/bin/Debug/net10.0/Anam.DiagnosticBudget.Tests.dll','cases',"$run/h0",'200000','0')
```

To reproduce the original aggregate-profile blockage, run separately because the expected worker exit code is nonzero:

```powershell
./scripts/measure-experiment008b.ps1 -Report "$run/original-profile.resources.json" -File dotnet -Arguments @('tests/Anam.DiagnosticBudget.Tests/bin/Debug/net10.0/Anam.DiagnosticBudget.Tests.dll','cases',"$run/original-profile",'100000','0')
```

The first 20-case original-profile run and its two reporting/CLI source preimages are preserved under `results/experiment-008-c1b/original-profile` and `original-profile-source`. The later reporting-only change serializes case-end totals after charging that evidence record. This does not alter VM behavior or work; the current source need not reproduce the old case-end record's pre-charge display byte-for-byte. Do not overwrite the historical evidence.

Original C1 mechanics and original C1 resource failure, with entirely unchanged sources:

```powershell
dotnet restore tests/Anam.ContextLearning.Tests --configfile NuGet.Config
./scripts/measure-experiment008b.ps1 -Report "$run/build-old.resources.json" -File dotnet -Arguments @('build','tests/Anam.ContextLearning.Tests','--no-restore','--nologo','-v:q','-p:UseSharedCompilation=false','-m:1') -LimitMiB 2048 -TrackChildren
./scripts/measure-experiment008b.ps1 -Report "$run/old-mechanics.resources.json" -File dotnet -Arguments @('tests/Anam.ContextLearning.Tests/bin/Debug/net10.0/Anam.ContextLearning.Tests.dll',"$run/old-mechanics")
```

```powershell
# Expected exit 1; original C1_FAIL is preserved, not fixed retrospectively.
./scripts/measure-experiment008b.ps1 -Report "$run/old-gate.resources.json" -File dotnet -Arguments @('tests/Anam.ContextLearning.Tests/bin/Debug/net10.0/Anam.ContextLearning.Tests.dll','budget',"$run/old-gate")
```

Expected original gate: 100,451 audit records, 73,600 VM instructions and 5,169 deliveries. With the original source/build location, result SHA-256 remains `d0999ecb5740a401bc450c2c3c9469eaf8ec37a2c22313bacb907058f5107b82`. Stack paths may differ at another build location. Original mechanics trace SHA-256 remains `173ce8785e5d9be02d4abb58d48ca389d34ad4ae8fa292db85df4bcda0b75739`.

`docs/Experiment-008-C1B-validation-inputs.json` records source/binary/specification hashes before D200K execution. `preimages.json` inventories the entire prior working tree, including uncommitted C1 source and historical artifacts. `source.jsonl.gz` stores source bytes in Base64 with hashes; `source-manifest.json` identifies the bundle. `traces.jsonl.gz` concatenates the four primary gzip members and decompresses to JSONL. `results.json` includes exact replay hashes and per-case/category costs. `resources.json` contains monitor sidecars; the final packaging monitor is a separate document because it finishes after its worker output.

`scripts/finalize008c1b.cjs` is an exclusive-create delivery helper using the original evidence paths. It streams every primary trace and independently reconstructs every ledger; it is not a command to overwrite published artifacts or run C2. Future protocol/code changes require newly named evidence and validation, not editing these records.
