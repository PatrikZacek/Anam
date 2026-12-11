# Reproducing 008-D1

This release is **008_D1_BLOCKED / D2_NOT_RUN**. There is no D2 runner, preregistration, seed list or freeze. Do not run a confirmatory matrix from these development fixtures.

Use .NET 10, CPU only, repository root, with the uncommitted dependencies preserved in `Experiment-008-D1-source-preimages.jsonl.gz` and the actual D1 source closure in `Experiment-008-D1-source.jsonl.gz`. Each JSONL row contains relative path, SHA-256 and base64 bytes. Restore to a **new** directory, reject traversal, verify each decoded hash, and never overwrite an existing file. `scripts/restore008d.cjs` automates this.

```powershell
node scripts/restore008d.cjs docs/Experiment-008-D1-source.jsonl.gz NEW_SOURCE_DIRECTORY
# Change to that directory; all output destinations below must be new.
./scripts/measure008c2.ps1 -Report build.resources.json -File dotnet -Arguments @('build','Anam.Experiment008D.sln','-m:1','-p:UseSharedCompilation=false','--configfile','NuGet.Config') -LimitMiB 2048 -TrackChildren
$env:DOTNET_gcServer='0'
$env:DOTNET_GCHeapHardLimit='0x10000000'
./scripts/measure008c2.ps1 -Report mechanics.resources.json -File dotnet -Arguments @('tests/Anam.Evidence.Tests/bin/Debug/net10.0/Anam.Evidence.Tests.dll','mechanics','mechanics') -TrackChildren
./scripts/measure008c2.ps1 -Report preflight.resources.json -File dotnet -Arguments @('tests/Anam.Evidence.Tests/bin/Debug/net10.0/Anam.Evidence.Tests.dll','preflight','preflight') -TrackChildren
```

Preflight intentionally reproduces the observed gate failure and returns exit code 1; preserve that result. It is not an expected scientific pass. Repeat using new output paths for independent-process replay. Compare `results.json` and decompressed or compressed traces; raw exception stack paths differ if rebuilding at another source root, so relocated result files require path-normalized comparison. Original same-build fresh-process artifacts match exactly without normalization. Process resource sidecars are nondeterministic and excluded from exact replay.

Original monitored builds, failed development assertion, corrected mechanics, preflight, independent replays and unchanged historical C2 engineering regression are retained under `results/experiment-008-d1/`. The consolidated results list their hashes and resource measurements. Historical preimages record the starting branch contents, including untracked dependencies. This task publishes only explicit new D files and copies evidence into a new result directory; it does not stage or commit historical files. No prospective scientific freeze commit exists because D1 failed.
