# 008-A engineering validation plan

Fixed before final independent runs; gates are not relaxed based on favorable observations.

Run the 25 named executable test groups in Anam.LocalPlasticity.Tests from fresh machines, then repeat the entire suite in a separate process. Compare complete streamed instruction/activation/mutation/transport traces and final protocol/capability snapshots by SHA-256 over decompressed streams. Runtime CPU/memory observations remain outside deterministic hashes. Both runs must exit zero and fit externally monitored limits. Keep failed development outputs.

Required gates: owner-native updates, history dependence, parameter and structural execution effects, independent synaptic effect, two owners, explicit causal interventions, permission/security tests, deterministic continuation/replay, historical compatibility, and resource compliance. Only all gates justify 008_A_LOCAL_PLASTICITY_ENGINEERING_PASS. Missing gates mean PARTIAL/BLOCKED/FAILED, never scientific success.

The tests cover A single/common-checkpoint/two-owner histories; B paired/unpaired/reversal; all four permission variants; fixed-code data reference; independent offline local-rule reconstruction; ID relabeling; Core freeze; invalid/protected/oversized/forbidden code and branches; foreign LINK/recruit denial; candidate checkpoint; code/RAM safe boundary; commit cap; activation and cumulative work/event limits; audit stop; duplicate/expired/zero/silence; saturation; cancellation and queued restore; read-only future trajectory. Timing is solely logical; no wall-clock value is supplied to VM.

Historical evidence is explicitly partitioned: archived source tests (007B/C snapshots match all 198/204 source hashes and execute only their named tests); consolidated 001–005 assertions on the later step3 snapshot (82 files match the 005 manifest, 15 shared sources differ, so this is compatibility evidence, NOT an original-005 replay); compatibility regressions on current changed Engine; historical artifact streaming hash verification. No full scientific matrix is relaunched. Historical CLR defaults are kept for the selected B/C tests and consolidated legacy compatibility tests; 006F is not included in this focused replay and its special GC policy is not silently applied elsewhere.

Exact initial byte maps are exported before final validation by the engineering-only CLI. Keep architecture, plan and byte maps in the final source/spec manifest. Assembly uses .NET 10, one type per file and ProjectReference. No external packages.

Commands from repo root (fresh output paths required):

~~~powershell
dotnet restore Anam.sln --configfile NuGet.Config
dotnet build Anam.sln --no-restore -m:1 -p:UseSharedCompilation=false
# General external watchdog; engineering example and byte maps only:
./scripts/measure-experiment008a.ps1 -Report results/008a-demo.resources.json -File dotnet -Arguments @('src/Anam.Cli/bin/Debug/net10.0/Anam.Cli.dll','008a','results/008a-demo')
./scripts/validate-experiment008a.ps1 -OutputDirectory results/008a-primary
./scripts/validate-experiment008a.ps1 -OutputDirectory results/008a-replay
node scripts/replay-experiment008a.cjs results/008a-primary results/008a-replay
~~~

If sandbox NuGet user configuration is unreadable, use process-local APPDATA and DOTNET_CLI_HOME pointing to writable local folders. This does not alter global settings. For historical originals, copy their exact source closure to a new staging folder and build there, never change the original snapshot. Final results include precise executed paths and resource records.

Before the final release replay, audit reservation was hardened to reserve two records per possible instruction plus queue/activation overhead before dequeue. Earlier successful 24-group runs remain preserved as pre-hardening evidence; a 25th regression checks stopping before an unaccounted partial activation.
