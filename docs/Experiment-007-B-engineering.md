# Experiment 007-B — Reliable multi-output communication and evaluation

**007_B_ENGINEERING_PASS.** Anam can transport, correlate, observe and jointly evaluate multiple computational outputs with bounded, deterministic, opt-in mechanisms. The unchanged private host witness passes **4/4 training and 16/16 held-out** with both serialized v2 observation and v3 transport. Two and three incomplete correlations are retained independently. This is engineering evidence, not autonomous synthesis.

JOINT_SYNTHESIS = NOT_RUN; AUTONOMOUS_TOPOLOGY_DISCOVERY = NOT_RUN; SEALED_TRANSFER = NOT_RUN; SCIENTIFIC_FREEZE = NOT_FROZEN.

## Initial architecture audit and preservation

The requested repository was on experiment/007-autonomous-computation at b00c04dc8fd5cb580d1eee6b1ff40cf9fe680f41, with existing uncommitted 006F/007 source and evidence. Branch experiment/007b-multi-output-protocol was created without resetting, stashing or committing that work. Source copies were applied with preimage SHA-256 checks. All pre-existing documentation/evidence hashes remain unchanged; the manifest includes their hashes and original changed-source preimages. Existing CLI edits were untouched.

The audit covered Experiment-007.md, Experiment-007-feasibility.md, Experiment-007-results.json, the original feasibility test, protocol v2, NeuralMachine input processing, circuit trial/scoring, behavioral feedback, snapshots and transaction RAM. V2 keeps one correlation and a 256-byte per-source bitmap per receiver; a newer epoch supersedes an incomplete old epoch. The unchanged 132-byte computation frame also has one correlation and source pair in RAM[0..7]. The scalar trial reads RAM[0..3] from one endpoint. Behavior v1 has scalar value/readiness pairs. CBEGIN descriptor v1 names one replacement target, and STAGE has a byte-sized length. Those publication constraints remain for 007-C.

The eight-neuron reference uses predicate sensors 0 and 2, computational outputs 1 and 4, and the original four sensor-to-output links. B1 passed before v3 implementation. The original witness builder and computation bytes were copied unchanged into a private engineering test; no witness is delivered to a learner. Engine code contains no Sum/Carry mapping or target formula.

## Versioned contracts and implementation

| Contract | Explicit selection | Behavior |
| --- | --- | --- |
| Output observation v1 | Core.ConfigureOutputObservation | Ordered endpoint IDs, 1–8 endpoints, 1–32 reserved correlation rows. Actual value, readiness, correlation, endpoint, completion and execution validity. |
| Concurrent transport v3 | CorrelationProtocolVersion = 3 plus per-target receiver contracts and ScheduleV3 | Fixed capacity 2–32, 1–8 configured sources, source bitmap and values, inclusive deadline, deterministic complete-group delivery. |
| Joint circuit trial v4 | CircuitTrialLimits.ContractVersion = 4 plus OutputEndpoints | Copied evaluator-private labels, actual paired execution, two isolated deterministic replays per training case, joint aggregate score. |
| Behavior response v2 | BehaviorVersion = 2 under trial v4 | Fixed-size, versioned, capacity-checked actual observations in author RAM; no expected labels, individual correctness, score or private code. |

Legacy v2, trial versions 1–3 and behavior v1 retain their original selection and meaning. V3 rejects ScheduleV2, and legacy machines reject ScheduleV3. The existing envelope structure carries an explicit wire version; v2 acceptance still requires version 2. No opcode, ISA encoding, neuron RAM limit or computation bytecode changed.

V3 buffers only transport metadata and values. When all configured sources arrive, it clears the explicitly configured scratch span (reference RAM[0..7]) once and invokes the same VM activation implementation for each input in configured source order, consecutively at the final arrival tick. It does not evaluate a target function or choose programs. This message-scoped scratch ownership is part of the opt-in receiver ABI; other RAM remains persistent. Buffering before activation avoids needing several copies of the receiver's RAM frame. Canonical source ordering also makes reversed sensor arrival safe.

First accepted source values win. Equal duplicates are suppressed; conflicting duplicates and deadline mismatches are explicit rejections. A completed slot remains a tombstone through its deadline, preventing repeated execution. A slot expires only when current tick exceeds its inclusive deadline. Expired incomplete slots increment the expiration counter. Late packets are rejected. Correlation IDs may be reused after cleanup; explicit scratch reset prevents stale readiness on reuse. A late packet carrying an old deadline cannot populate a new group.

Capacity includes incomplete slots and completed tombstones. A full receiver rejects the new group without eviction. ScheduleV3 success means enqueued, not delivered: rejection counters are available even with auditing disabled, and audit records identify rejection reasons. SEND queue exhaustion faults execution explicitly. There is no unlimited runtime queue or dictionary: receiver targets are bounded by population, slots by configured capacity, and events by MaximumPendingEvents. Identical output observations are idempotent; conflicting repeats invalidate the record. Unreserved correlations cannot populate an observation row. A missing output stays Ready=false even when its stored value is zero.

Completion requires a drained scheduler. Execution validity is independent of readiness and correctness: an otherwise fault-free trial with a missing endpoint remains execution-valid, scores zero, and exposes missing readiness. Fault/interrupt status conservatively applies across the observation batch. An interrupted bounded group is not implicitly retried; restore a prior checkpoint for retry. Cancellation is checked at scheduler boundaries, and VM faults remain explicitly invalid.

## Joint scoring, isolation and response layout

The engineering evaluator maps the first configured output to Sum and the second to Carry. Every required identity must occur exactly once, have the expected correlation, be ready, complete and execution-valid, and match its expected value. All four training cases are scored jointly, producing 0–4. Expected values stay in copied evaluator-only training objects. Feedback-disabled trials expose zero aggregate score, while execution validity keeps its historical meaning.

Behavior response v2 occupies **4 + 5 × capacity × endpoint-count bytes**. Header bytes are version=2, case count, endpoint count, reserved zero. Each record is correlation low byte, correlation high byte, endpoint ID, observed value (zero if unavailable), and flags: ready=1, completed=2, execution-valid=4. Rows follow training-case order and endpoints follow configured mapping order. Unused capacity remains zero. The entire configured region is cleared before CBEGIN/CTRIAL and before encoding; invalid, unsupported or unavailable responses stay zero. No score or instruction-cost field exists in v2; CTRIAL retains its separately gated aggregate score register.

For the reference, descriptor v1 occupies RAM[192..199], behavior v2 occupies [200..243] (44 bytes), and the test driver stores status at 248, 249 and 251. The test driver stages no program and uses replacement target 255. Thus it can evaluate the installed private circuit without receiving its bytecode. Host traces necessarily contain diagnostic witness code; those evaluator artifacts are not learner responses or policy inputs. Held-out execution runs outside training and does not write author response RAM.

## Exact bounded state accounting

Neuron RAM remains **8 × 256 = 2,048 bytes**. The reference retains the original 132-byte program per computational endpoint and original topology. No additional VM instructions are inserted into programs. Per-message scratch uses eight existing bytes at each receiver, not expanded RAM.

The declared logical receiver budget is **48 + S + C × (13 + S)** bytes: five 32-bit configuration fields (20), three 64-bit counters (24), 32-bit peak occupancy (4), S source IDs, and C slots each containing occupancy marker (1), correlation (2), deadline (8), bitmap (1), completion flag (1), and S values. Expiration is derived from deadline/current tick; no independent clock or unbounded history exists. With capacity three, two single-source sensors consume 2 × 91 bytes and two dual-source endpoints consume 2 × 95 bytes: **372 logical bytes**.

The observer budget is **16 + 4E + C × (2 + 10E)** bytes: version/capacity and fault baseline, ordered endpoint IDs, correlation reservations, and immutable output records. At 32 rows and two endpoints this is **728 bytes**. Shared queue-peak/interruption counters add **20 bytes**. A transient complete-group envelope array has at most eight 15-byte logical envelopes (**120 bytes**). Total reference communication budget is **1,240 logical bytes**, in addition to existing RAM/program/event/graph state. Trial memory admission charges two communication copies conservatively and retains the pre-existing v2 allowance; legacy contracts with no new observer/transport get zero additional admission charge.

These are exact declared logical field budgets, not claims about CLR heap size. Object headers, array references, padding, dictionary backing storage and returned diagnostic copies cost additional managed memory. Persistent collections are bounded; transient group size is bounded by eight. Measured managed allocation and process memory below include those runtime costs. The diagnostic observer uses 32 rows for the 20-case reference; CTRIAL's fork retains only its current case and the RAM response is bounded separately.

## Snapshots and deterministic replay

MachineCheckpoint is an opaque, detached in-process checkpoint available with no open circuit proposal or active fork. Restore creates another clone, including pending event metadata, per-source values/bitmaps, tombstones, counters, observations, RAM/programs, graph, audit and clock. Repeated restores cannot alias each other. CommunicationSnapshot provides deterministic diagnostic state; trial v4 evaluations include it in replay comparison. Concurrent receiver state also participates in circuit conflict hashing. V3 proposals require cleaned/quiescent correlation state. No multi-program publication extension was introduced.

Pending two/three-correlation snapshots replay exactly, including audit and final state. Fresh-instance reference replay and separate-process compressed replay are exact. The original 007 gzip trace also reproduces byte-for-byte. Checkpoint disk deserialization and cross-machine reproduction are not implemented or claimed; separate-process replay reconstructs the fixture and replays the schedule.

## Validation

The full existing test executable passes 001–006F, the unchanged 007 feasibility tests, and 007-B. The solution builds with zero warnings/errors. The 007-B executable reports 6484 assertions, including repeated queue/reservation checks in resource workloads; this count is not a count of independent scientific trials.

Coverage includes serialized v2/v3 inputs; two and three overlaps; reversed input and output completion order; duplicate inputs; actual duplicate/conflicting output observations; delayed/expired inputs; mismatched correlations and deadlines; missing first/second outputs; two valid zeros; a valid zero plus missing output; receiver-level capacity exhaustion; completed/expired ID reuse; snapshot/restore and deterministic replay. Joint controls cover both correct, either wrong, both wrong, either missing, wrong/swapped endpoint, correlation mismatch, unfinished scheduler, VM fault and zeros. Information controls change private labels while comparing full feedback-disabled author RAM, verify copied labels, absent staging/private witness delivery, held-out isolation, stale-response clearing, version/capacity rejection and unchanged legacy contracts.

## Comparable resource measurements

Both versions run the same 1,000 serialized reference cases with identical VM limits, observation configuration and audit enabled. Tests run CPU-only; no Ollama, model API, GPU work or system resource changes were used.

| Measurement | Serialized v2 | Serialized v3 |
| --- | ---: | ---: |
| VM instructions | 126000 | 126012 |
| Delivered spike events | 6000 | 6000 |
| Transmitted spikes | 4000 | 4000 |
| Peak queued events | 4 | 4 |
| Peak v3 receiver slots, serialized | N/A | 1 |
| Process CPU ms | 31.25 | 31.25 |
| Wall ms | 23.8837 | 34.5135 |
| Managed allocated bytes | 11344824 | 12736040 |
| Sampled process working set | 50266112 | 55058432 |

Overlapping tests reach exactly two and three slots per receiving computational neuron. V3 adds **12 VM instructions** over these 1,000 cases, caused by the unchanged frame's extra correlation-high-byte branch after explicit zeroed scratch at low-byte-zero correlation boundaries. Added spike events: zero. Measured managed allocation difference: **1391216 bytes** across the workload. Whole engineering run: 359.375 CPU ms, 378.2225 wall ms, 49555552 allocated bytes and 58900480 peak process working-set bytes.

These single local ordered samples include JIT/GC and process noise; CPU accounting has coarse resolution and sampled working set is not isolated retained-buffer size. They establish measured overhead, not a speed or memory-efficiency improvement. Timing/memory are excluded from deterministic traces and stored in results JSON.

## Reproduction

From D:\02_DEV\GIT\Anam, with the existing .NET 10 SDK/dependencies:

```powershell
dotnet build Anam.sln -m:1 --no-restore
dotnet run --project tests/Anam.Tests --no-build
New-Item -ItemType Directory -Path results -Force
dotnet run --project tests/Anam.Tests --no-build -- 007b results/007b-first.json.gz
dotnet run --project tests/Anam.Tests --no-build -- 007b results/007b-second.json.gz
node scripts/verify-experiment007b.cjs results/007b-first.json.gz results/007b-second.json.gz
dotnet run --project tests/Anam.Tests --no-build -- 007-feasibility results/007-legacy.json.gz
node scripts/verify-experiment007.cjs results/007-legacy.json.gz
```

The standalone 007b command runs only engineering witnesses and controls. The full regression executable retains its existing legacy mechanics tests. No autonomous 007 learner, policy comparison, scientific synthesis benchmark or sealed evaluation is run. Existing evidence is never regenerated in place.

## Remaining work

Recommend **Experiment 007-C — Atomic Multi-Program Circuit Transactions**. It must design bounded multi-program staging, isolated trials, rollback and atomic publication for several computational neurons. Descriptor v1 still replaces at most one program; two unchanged 132-byte frames still cannot fit one byte-sized STAGE buffer. Automatic recruitment, topology discovery, candidate generation, new learning/search policies, memory subsystems, Rust and hardware migration remain out of scope. No scientific PASS or learner freeze is claimed.
