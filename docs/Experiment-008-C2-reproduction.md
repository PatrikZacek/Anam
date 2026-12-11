# 008-C2 reproduction

Use PowerShell, Node.js and .NET SDK 10.0.302 / runtime 10.0.10 on Windows, from D:\02_DEV\GIT\Anam. All destinations must be new. No GPU, Ollama or model service is used. The original C1/C1B files are unmodified; their dependency bytes are included in the C2 source bundle because they were uncommitted at the prospective freeze.

```powershell
dotnet restore tools/Anam.Experiment008C2 --configfile NuGet.Config
./scripts/measure008c2.ps1 -Report results/c2-build-new.resources.json -File dotnet -Arguments @('build','tools/Anam.Experiment008C2','--no-restore','--nologo','-v:q','-p:UseSharedCompilation=false','-m:1') -LimitMiB 2048 -TrackChildren
dotnet restore tests/Anam.ContextConfirmation.Tests --configfile NuGet.Config
./scripts/measure008c2.ps1 -Report results/c2-test-build-new.resources.json -File dotnet -Arguments @('build','tests/Anam.ContextConfirmation.Tests','--no-restore','--nologo','-v:q','-p:UseSharedCompilation=false','-m:1') -LimitMiB 2048 -TrackChildren
$env:DOTNET_gcServer='0'
$env:DOTNET_GCHeapHardLimit='0x10000000'
./scripts/measure008c2.ps1 -Report results/c2-fixtures-new.resources.json -File dotnet -Arguments @('tests/Anam.ContextConfirmation.Tests/bin/Debug/net10.0/Anam.ContextConfirmation.Tests.dll','results/c2-fixtures-new')
./scripts/measure008c2.ps1 -Report results/c2-statistics-new.resources.json -File node -Arguments @('scripts/test-statistics008c2.cjs')
```

One complete development case, without executing any confirmatory history:

```powershell
./scripts/measure008c2.ps1 -Report results/c2-dev-fsm-new.resources.json -File dotnet -Arguments @('tools/Anam.Experiment008C2/bin/Debug/net10.0/Anam.Experiment008C2.dll','engineering','0','FSM','results/c2-dev-fsm-new')
```

The final engineering preflight runs development indexes 0..3 with all six conditions and independently repeats each in a fresh process. Final evidence is under results/experiment-008-c2-engineering/final; engineering export under final-analysis-v2. Histories here use the engineering domain, not the forty registered seeds. The negative watchdog fixture deliberately uses a 1 MiB test threshold and must produce RESOURCE_LIMIT_EXCEEDED; this does not modify study limits.

After the prospective freeze commit exists, reproduce the full registered matrix with all independent replays:

```powershell
./scripts/run008c2.ps1 -OutputDirectory results/c2-reproduction-new
./scripts/measure008c2.ps1 -Report results/c2-analysis-new.resources.json -File node -Arguments @('scripts/analyze008c2.cjs','results/c2-reproduction-new','results/c2-analysis-new')
```

The runner verifies the committed freeze document, every frozen source/specification/binary hash before execution, before each history and after the matrix, and verifies each case's results and gzip trace against its independent replay. It refuses existing output directories and stops on technical/resource/replay failure. There are 240 primary cases and 240 replays, but only forty paired scientific history units. A new reproduction is not additional independent evidence.

Rebuilding with a changed compiler, runtime, source path or dependency may change frozen binary hashes. Do not edit freeze.json to bypass that check. Restore exact original binaries from Experiment-008-C2-binaries.jsonl.gz into a separate checkout when exact-binary replay is required; each JSONL record has path, SHA-256 and Base64 bytes. Restore source similarly from source.jsonl.gz only into a fresh directory, validate relative paths stay within that directory, and verify hashes before writing/using files. The prospective commit contains only new C2 files, so the bundle is necessary to reconstruct uncommitted C1/C1B dependencies elsewhere.

The analysis streams every primary trace to independently reconstruct delivery/instruction-or-transition/audit/evidence costs and validate the independent JavaScript schedule generator against actual training inputs. It compares complete result and trace hashes before inference. It exports per-case summaries and complete diagnostic observations, all primary traces as concatenated gzip members, complete raw case results as gzip JSONL, resource sidecars, paired statistics and family summaries. Resource/CPU sidecars are nondeterministic and excluded from exact replay identity.

Use Ctrl+C to stop. Preserve partial directories and monitor records. Never silently rerun only failing histories or overwrite a published result. The fixed study runner has a 180-second deadline per process, 512 MiB sampled process-sum runtime ceiling and separate 2 GiB build guard. Source/binary manifests, exact schedules, preregistration, engineering evidence and final report are all separate artifacts; mechanical completion must not be interpreted as functional learning success.
