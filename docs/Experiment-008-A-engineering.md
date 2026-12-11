# Experiment 008-A — engineering result

**008_A_LOCAL_PLASTICITY_ENGINEERING_PASS**, limited to the declared bounded fixtures. Both independent release processes passed 25/25 test groups. Complete instruction/register, activation/RAM, mutation and transport evidence matches exactly: decompressed SHA-256 `30b0be1abbde9f5206cd6d4d2d6fa5b15f75fc5c128a18c0dc49ccbe8528fe1b`. No 008-B scientific execution occurred.

## Observed mechanism

Homeostasis changes the executed threshold from 3 to 5 after high activity and to 1 after low activity. Identical diagnostic payload 3 after complete fast/trace reset yields 0 versus 1 readout events. Silent subsequent windows lower the high-history threshold again. The two-owner fixture reproduces independent changes in the same machine. The structural known-mode fixture keeps the second event's ADD result 13, retains RAM history=2 at COMMIT, then executes the patched SUB byte and produces 7 on the next input 10. This reuses the mechanism of 004; it is not a new algorithm discovery.

Paired sequence exposure yields cue-only responses [1,0], unpaired [0,0], and reversal [0,1] without a Core write or reset. Paired exposure costs 190 deliveries, 3,041 instructions and four changed commits; unpaired 184/2,984/0. Paired plus reversal cumulatively costs 383 deliveries, 6,124 instructions and twelve changed commits. All include clocks, relays and readout; no candidate-search accounting is used. Both owners show changed-code commits after reversal.

S0 and SS retain threshold 4 and have no cue response; SC and SSC respond to the paired cue. SSC is not claimed superior to SC. Synaptic closure alone blocks transmission in the independent fixed-code fixture. Restoring initial open synapses alone in the trained sequence clone does not remove its code-mediated response; that null causal result is expected and retained. Code reset, joint reset, path cut and owner removal do remove the response. Fixed-code RAM configuration matches the code-parameter reference.

## Safety, provenance and replay

All 25 named tests and per-fixture counters are in results.json. The final safety addition reserves audit capacity before dequeue, avoiding an unaccounted partial activation; the earlier successful 24-group runs remain preserved. Parameter writes and the structural opcode are linked to issuing PC, owner, local state and subsequent executed bytes. Candidate rejection preserves prior RAM writes and active code, not a fictional whole-activation rollback. Checkpoints preserve pending envelopes, private buffers, local contracts/commit counts and cumulative work. Diagnostic intervention clones never reenter training.

Actual starting working-tree preimages are preserved under Experiment-008-A-preimages/ and hashed in the release freeze. The original branch had substantial uncommitted work; nothing was reset, stashed, cleaned or committed. The delivery branch is experiment/008a-local-neural-plasticity.

## Historical verification

33 published artifact hashes verified; 119 historical files were streamed into the inventory. Exact original-source B/C regression copies match 198/198 and 204/204 source files. Current-engine compatibility tests for 001,003A/B,004/teacher,005 and 007B/C pass in separate processes. C1 neutral engineering checks also pass. The consolidated step3 copy passes legacy assertions, but 15 shared source files differ from original 005; it is explicitly compatibility evidence, not an exact original-005 replay. No C2/G or other full historical scientific matrix was rerun. Original historical outputs remain unchanged.

## Resources and retained development evidence

Final release process-sum maximum: 229326848 bytes (218.70 MiB), below 512 MiB. Each release process completed in under two seconds. The outer watchdog samples every 25 ms; maximum observed release gap is about 52.5 ms. Worker and watchdog peaks are separately recorded. Whole-machine event/instruction/audit limits and candidate sizes are independently tested. The 2,000,000-instruction limit test disables audit to exercise the work cap without first hitting the separate audit cap; live adaptation fixtures keep audit enabled.

Compilation and historical checks are separate records. A measured compilation reached 543,592,448 bytes (518.41 MiB); this is not hidden inside a worker-only figure or applied retroactively to the experimental harness. Initial uninstrumented development compilations have no measured peak claim. A first CIM compilation-monitor attempt was blocked by sandbox access and was stopped; the later read-only monitored retry succeeded. Development dev01 failed the SC permission mapping; its result and trace remain preserved. No experimental harness resource violation was observed. External packaging is monitored separately in Experiment-008-A-packaging-resources.json. Sampling is not an OS-enforced hard allocation cap.

Reproduce using the commands in [validation plan](Experiment-008-A-validation-plan.md), always with new output directories. Architecture, exact byte maps, final source closure, original preimages and freeze hashes accompany the report. The 008-B document is a proposed confirmatory study, not an executed or retrospectively fitted result.

The C1 neutral fixture's compressed trace also exactly reproduces its historical artifact: SHA-256 a1309ffccf3f58c0b334cec5f564a1100e9c3a8214941fe2dc2e2ce19034e1e6. This is an actual trace comparison, distinct from hash-only verification.

The streamed source bundle contains the exact release closure and historical B/C source versions. Restore it into a NEW directory using:

~~~powershell
node scripts/restore-experiment008a.cjs docs/Experiment-008-A-source-bundle.jsonl.gz results/008a-restored-source
dotnet restore results/008a-restored-source/historical/007B/tests/Anam.Tests --configfile NuGet.Config
dotnet build results/008a-restored-source/historical/007B/tests/Anam.Tests --no-restore -m:1 -p:UseSharedCompilation=false
./scripts/measure-experiment008a.ps1 -Report results/008a-restored-B.resources.json -File dotnet -Arguments @('results/008a-restored-source/historical/007B/tests/Anam.Tests/bin/Debug/net10.0/Anam.Tests.dll','007b')
# Repeat with 007C and the argument 007c for its independent historical regression.
~~~

Original execution records, including failed development and blocked monitoring, are delivered under results/experiment-008-a-engineering. Command arguments inside those records retain their actual staging paths as provenance.
