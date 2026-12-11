# ANAM-008D-v3 reproduction

Run from D:\02_DEV\GIT\Anam using PowerShell, Node.js and .NET SDK10.0.302/runtime10.0.10, CPU only. Every output directory/report below must be new. Preserve partial runs. No GPU, Ollama, model service or paid API participates in simulation.

## Exact source and historical dependencies

Prospective freeze contains source/dependency and binary bundles. Each gzip JSONL row has a relative path, SHA-256 and Base64 bytes. Restore only into a fresh directory, reject traversal, verify decoded hashes, and never overwrite an existing file. Existing scripts/restore008d.cjs provides this bounded restore operation for bundles with these fields. Historical D1/C2 bundles and their manifests remain unchanged. The only original-source edit is SimulationOptions.DiagnosticAuditProfileVersion opt-in validation; exact prior bytes are in the D1B source-preimages bundle and results/experiment-008-d1b-v2/SimulationOptions.cs.a100k-preimage. Default zero retains original resource behavior and JSON representation.

A prospective commit does not commit unrelated pre-existing user files. Restore the exact dependency bundle when checking out elsewhere, since the original tree had untracked D1/C1 dependencies. Frozen binaries permit exact-binary replay; a different SDK, source path or dependency may change compiler/PDB hashes. Never edit the freeze hashes to bypass that distinction.

## Engineering

```powershell
./scripts/measure008dv3.ps1 -Report results/dv2-build-new.resources.json -File dotnet -Arguments @('build','tools/Anam.Experiment008D3','--configfile','NuGet.Config','-m:1','-p:UseSharedCompilation=false') -LimitMiB 2048 -TrackChildren
./scripts/measure008dv3.ps1 -Report results/dv2-test-build-new.resources.json -File dotnet -Arguments @('build','tests/Anam.ResourceSafeEvidence.Tests','--configfile','NuGet.Config','-m:1','-p:UseSharedCompilation=false') -LimitMiB 2048 -TrackChildren
$env:DOTNET_gcServer='0'
$env:DOTNET_GCHeapHardLimit='0x10000000'
./scripts/measure008dv3.ps1 -Report results/dv2-fixtures-new.resources.json -File dotnet -Arguments @('tests/Anam.ResourceSafeEvidence.Tests/bin/Debug/net10.0/Anam.ResourceSafeEvidence.Tests.dll','results/dv2-fixtures-new') -TrackChildren
./scripts/run008dv3.ps1 -Mode engineering -OutputDirectory results/dv2-development-new
./scripts/measure008dv3.ps1 -Report results/dv2-engineering-analysis-new.resources.json -File node -Arguments @('scripts/analyze008dv3.cjs','results/dv2-development-new','results/dv2-engineering-analysis-new','engineering') -TrackChildren
./scripts/measure008dv3.ps1 -Report results/dv2-statistics-new.resources.json -File node -Arguments @('scripts/test-statistics008dv3.cjs') -TrackChildren
```

The runner uses twelve development histories and all six conditions, with primary and independent-process replay per case. The analyzer checks complete 160/4/76 counts, complete result/trace equality, independent physical schedules, repeated frozen predictions, full trace-recounted resource ledgers, provenance and per-condition costs. engineering-load mode repeats reads of those development files to exercise240-case serialization scale; it creates no scientific samples and runs no confirmatory learner. Do not confuse its row count with independent histories.

Historical regression: build tests/Anam.Evidence.Tests with restore enabled and the build monitor above. Run its mechanics mode for PASS and preflight mode for the original expected BLOCKED/exit1 after150 episodes. Compare complete mechanics traces with original D1; exception stack paths in relocated builds can differ. Build/run tests/Anam.ContextConfirmation.Tests using its single fresh-directory argument for default C2 compatibility. Do not rerun historical scientific matrices unnecessarily. The current profile fixtures also explicitly reject160000 audit capacity without the opt-in flag, reject160001 with it, and exercise enforced instruction exhaustion.

The artificial watchdog fixture runs node -e 'setTimeout(()=>{},3000)' with -LimitMiB1 and must report RESOURCE_LIMIT_EXCEEDED. This is an isolated guard test, not a study budget. Always inspect both monitor status and worker exitCode: a resource PASS alone does not mean a worker completed its protocol. The final runner additionally requires COMPLETE and exact operation counts.

## Scientific reproduction after the prospective freeze commit

```powershell
./scripts/run008dv3.ps1 -Mode scientific -OutputDirectory results/dv2-scientific-replay-new
./scripts/measure008dv3.ps1 -Report results/dv2-scientific-analysis-new.resources.json -File node -Arguments @('scripts/analyze008dv3.cjs','results/dv2-scientific-replay-new','results/dv2-scientific-analysis-new','scientific') -TrackChildren
```

The runner verifies the committed freeze and all source/specification/binary hashes before execution, each history and afterward. Do not rebuild frozen binary paths immediately before exact-binary reproduction unless hashes remain identical. Forty new registered histories times six conditions give240 primary cases; each repeats in a new process. No case ledger is reset or split across processes. Replays and held-out draws are not independent history units. All runtime processes use512 MiB process-sum monitoring; compilation uses2 GiB separately. Sampling gaps/CPU and discovered helpers are retained in resource sidecars; this is not an OS hard allocation cap.

Analysis streams complete traces, preserves raw cases in case-results.jsonl.gz, and exports compact results/metrics and paired inference. The frozen publication script accepts a completed analyzed directory and refuses overwriting docs artifacts. Use a fresh restored checkout for re-export; never delete old reports just to rerun publication. Source bundles and source manifests preserve exact freeze inputs; postrun reports do not alter registered criteria. A technical failure stops the scientific sequence and requires separately versioned correction, never selective silent reruns.

## V3 process identity and preservation
The authoritative v3 engineering results are in results/experiment-008-d3-engineering and docs/Experiment-008-D3-engineering*. The original v2 run remains interrupted; its 58 complete cases are never pooled or reused as v3 scientific data. V3 leaves every pre-existing source and artifact unchanged. The existing v2 VM resource profile and update programs are shared dependencies. scripts/process-identity008dv3.ps1 checks PID plus UTC birth time normalized to CIM microseconds, verifies parent chronology, retains previously observed orphans, and revalidates identities before reads or termination. Historical PID-only measure008c2.ps1 remains available for historical reproduction but is not used by v3.
Run the identity fixtures with: pwsh -NoProfile -File tests/Anam.ProcessIdentity.Tests/test-process-identity008dv3.ps1 -Output results/identity-new.json. Run the parent/allocate/wait helper through measure008dv3.ps1 for live descendant, memory-stop and timeout checks. For allocate use the dedicated 220 MiB fixture threshold; wait uses one second. These are explicit negative fixtures, not scientific budgets. Limits remain512 MiB runtime and2 GiB build. Monitor topology discovery is sampled; it is not an OS hard memory cap and can miss unobserved short-lived process generations between samples.
