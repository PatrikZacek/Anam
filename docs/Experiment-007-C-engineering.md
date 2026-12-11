# Experiment 007-C — Atomic Multi-Program Circuit Transactions

**007_C_ENGINEERING_PASS.** Two unchanged 132-byte computational programs can be staged in bounded slots, evaluated together in isolated forks, and published with their four links by a single CCOMMIT. The resulting circuit passes **4/4 training and 16/16 held-out engineering reference cases**, plus two overlapping correlations completing in reverse order. No autonomous synthesis is claimed.

JOINT_SYNTHESIS = NOT_RUN; AUTONOMOUS_TOPOLOGY_DISCOVERY = NOT_RUN; SEALED_TRANSFER = NOT_RUN; SCIENTIFIC_FREEZE = NOT_FROZEN.

## Audit, scope and preservation

This continues the uncommitted 007-B state on branch experiment/007c-atomic-multi-program-transactions. The prior branch was experiment/007b-multi-output-protocol; both share Git HEAD b00c04dc8fd5cb580d1eee6b1ff40cf9fe680f41 because prior user work was not committed. The manifest identifies actual source preimages, not just that commit. No reset, stash, discard or commit was performed. All **58 historical evidence files**, including the four 007-B artifacts, retain their hashes.

The audit covered CircuitProposal, CBEGIN/CTRIAL/CCOMMIT/CABORT, STAGE and interpreter capabilities, RAM layout, fork isolation, v3 correlation state, replay and behavior response. Existing STAGE has a byte length and one candidate buffer; two 132-byte frames cannot fit one 255-byte stage. CBEGIN descriptor v1 names one target. The existing publication path already clones the neuron array and fabric before swapping them at a single-threaded scheduler boundary. 007-C extends that path to an immutable set of program replacements instead of adding an opcode or expanding RAM.

Core, Experiments and CLI source are unchanged by this checkpoint. Engineering witnesses and host byte-transcription drivers live only in the existing test project. No learner, new search policy, topology discovery, recruitment transaction, memory subsystem, GPU/model API, Ollama process or system resource change is involved.

## Opt-in contract and descriptor layout

Select CircuitTrialLimits.MultiProgramVersion = 1 together with existing joint ContractVersion = 4. Configure MaximumStagedPrograms and MaximumStagedBytes explicitly; defaults are zero and preserve legacy publication. Supported bounds are 1–8 programs and 1–2040 aggregate bytes per author, each program also constrained by the existing 1–255-byte circuit program limit. MaximumOpenProposals bounds the union of staging and prepared owners. Stage operations have a lifetime cap of MaximumCandidates × MaximumStagedPrograms; abort cannot reset this budget.

No ISA encoding changes. Existing CBEGIN reads a version-2 descriptor:

| Operation | Bytes | Meaning |
| --- | --- | --- |
| Stage one program | [2, 0, target] | Copy the author's current STAGE candidate into an owned target slot, then clear that scratch candidate. |
| Prepare complete set | [2, 1, M, members[M], P, targets[P], E, edges[3E]] | Consume exactly the staged target set and create one closed-circuit proposal. Each edge is source, target, strength. |

CBEGIN returns 1 for a successfully staged slot or successfully prepared proposal; the operation is explicit in the descriptor. Stage is not a trial or publication. Duplicate targets, missing programs, mismatched sets, nonmember targets, malformed bytecode, bad links, unsupported versions, disabled editing and resource exhaustion fail explicitly. Failed staging/preparation clears the author's unpublished multi-program work. Attempting to stage while a proposal is prepared fails closed and discards that proposal; abort first to start another set. Other authors' staging is unaffected.

Reference layout: program scratch RAM[0..131] reused twice; descriptor RAM[160..182] (23 bytes); unchanged behavior v2 RAM[200..243] (44 bytes); driver status bytes 248–251. The descriptor must not overlap the response region cleared by CBEGIN. RAM remains **256 bytes per neuron**, eight allocated neurons. Four computational/I/O participants remain neurons 0, 1, 2 and 4; neuron 3 is the private test driver. No automatic neuron recruitment occurs.

## Isolation, publication and rollback

Stage copies validated bytecode into author-owned slots; it neither installs programs nor changes topology. Prepare requires an exact target set, closed member graph, quiescent member queue and cleaned v3 receiving state. It captures member versions, RAM/programs, incident links, envelopes and receiver state. Prepared byte arrays do not alias author RAM, the current STAGE candidate or caller-visible diagnostics. Targets are stored in canonical identity order.

CTRIAL applies every replacement and proposed edge to a private fork, then uses the unchanged 007-B joint evaluator and response format. Each training case is replayed twice. Both programs execute in the same fork. A fault or budget failure in either program invalidates the whole trial; live member state remains untouched. Expected labels stay evaluator-private. A feedback-disabled control changes labels and confirms identical complete author RAM despite a different private score.

CCOMMIT checks the valid trial, training version and exact live circuit hash. It allocates/clones all replacement neurons, installs all proposed programs into those private objects, prepares the complete fabric and inbox map, checks link/audit limits, and prepares the committed audit record **before** publication. Only then does it swap live references and increment member versions/program-write counters. There are no callbacks or allocating operations between those swaps; scheduler execution cannot observe an intermediate program set. Every modified neuron gets reset RAM as in legacy installation; fork RAM, queues, output values and rewards are never imported.

This is atomicity relative to the existing single-threaded scheduler, not a guarantee for simultaneous host calls or process-crash persistence. CABORT discards staged/prepared work. Failed preparation, trial/commit rejection, author VM fault and scheduler cancellation cannot partially publish a program set. Unpublished work is discarded on author faults/interruption. A later successful transaction is not undone by a stale author's commit. No post-commit historical undo command is introduced.

Execution validity retains its historical meaning: an execution-valid but functionally incorrect circuit may be committed. Fitness remains the separately gated 0–4 score. Trial and commit are single-use; a redundant CTRIAL returns unavailable feedback without recomputing or revoking the immutable earlier valid trial, matching the existing contract. No change is made to legacy descriptors, trial versions or the ISA.

## Memory and state bounds

The reference configures two slots and 264 bytes per author, four owners and 64 candidate attempts, giving at most 128 stage operations. A second boundary control successfully holds **two 255-byte programs** and then frees them with CABORT. Program values are runtime-managed bytecode staging, not a new RAM bank addressable by computation instructions.

The conservative publication reservation is:

    4 + 3 × MaximumOpenProposals × (4 + 8 × MaximumStagedPrograms + MaximumStagedBytes)

It accounts for the global operation counter, author identity, slot target/length metadata, bytecode payload and three working/owned-copy allowances. At reference limits it is **3,412 logical bytes**. Preparation additionally charges two copies of the actual 264-byte replacement set (**528 bytes**), for **3,940 extra admission bytes** on top of existing snapshot/fork/communication accounting. Disabled multi-program contracts add zero to this admission budget.

This logical bound excludes CLR headers, alignment, backing-array references and detached host audit evidence; those are included in measured process/allocation consumption, not claimed to equal packed logical bytes. Slots, owner dictionaries, stage operations, proposals, events and audit records are all bounded. No unlimited host queue or candidate dictionary was added. Existing per-program, instruction, event, graph and audit limits remain enforced.

## Checkpoints and provenance

CapturePublicationSnapshot exposes detached host-only target/code/hash provenance and bounded staging counters. CircuitAttempt.Programs contains every proposed target and program hash; legacy attempts omit this field entirely. These diagnostics are not VM feedback.

A checkpoint taken after only the first program is staged restores exact owned bytes and operation budgets. Continuing both original and restored machines through stage/prepare/trial/commit produces identical full communication state and transaction audit. Checkpoints still reject an open prepared proposal or active trial; serializing prepared transactions to disk is not introduced. Separate-process reproduction rebuilds the engineering fixture and replays the schedule. Fresh-VM and separate-process compressed traces match exactly.

Private witness bytes are present in the private engineering driver and host trace because this checkpoint tests VM-driven staging. That driver is explicitly not a learner or candidate-generation policy. Nothing is supplied to an autonomous policy, and behavior response v2 contains only actual observations. Existing 007 and 007-B reports and traces are not rewritten.

## Validation and results

Build: zero warnings and zero errors. Full existing executable: 001–006F, original 007 feasibility, 007-B and 007-C pass. The 007-C suite reports **423 assertions**, including scheduling checks. Original 007 and 007-B gzip traces reproduce byte-for-byte under the new engine. Whitespace validation uses the repository's existing CRLF convention.

Controls cover: no publication during either stage/prepare/trial; exact two-program/four-link commit; 264-byte combined staging and 510-byte boundary staging; missing/invalid second program; duplicate/outside targets; malformed/unknown descriptor; invalid links; slot/byte/memory/owner/operation limits; second-program VM fault; instruction exhaustion; author fault; abort; cancellation; changed training; pending queue and incomplete correlation state; competing authors; restaging; mutable scratch after prepare; repeated trial/commit; disabled editing; opt-in gate; feedback-disabled label isolation; and execution-valid incorrect results. Failure comparisons use the full closed-circuit state, including member RAM, code, links, versions and events. Author status, audit, resource use and logical time can advance without changing that protected circuit.

The published reference passes 4/4 training and 16/16 held-out engineering cases and two interleaved correlations with reversed completion. No held-out training or sealed scientific run occurs.

## Resources

The reference publication plus 20 serialized and two overlapping cases records 4432 charged VM instructions, 137 delivered live events, 88 transmitted live spikes, two program writes, zero faults, four links and a drained final scheduler. Queue peak is 6; computational pending-correlation peak is two. The isolated joint trial accounts for 1008 instructions and 48 fork events over its two replays per case. Live delivered-event counters exclude private fork events; charged VM instruction totals include trial work.

Whole engineering suite, including fresh replay and controls: 312.5 process CPU ms, 321.1902 wall ms, 41299448 managed allocated bytes and 57819136 peak process working-set bytes. Timing and memory are outside deterministic traces. These are local measurements, not performance-improvement claims or scientific synthesis budgets. Computation frames themselves remain unchanged; staging/transcription and transaction control add engineering overhead.

## Reproduction

From D:\02_DEV\GIT\Anam, with existing .NET 10 dependencies:

```powershell
dotnet build Anam.sln -m:1 --no-restore
dotnet run --project tests/Anam.Tests --no-build
New-Item -ItemType Directory -Path results -Force
dotnet run --project tests/Anam.Tests --no-build -- 007c results/007c-first.json.gz
dotnet run --project tests/Anam.Tests --no-build -- 007c results/007c-second.json.gz
dotnet run --project tests/Anam.Tests --no-build -- 007b results/007b-replay.json.gz
dotnet run --project tests/Anam.Tests --no-build -- 007-feasibility results/007-replay.json.gz
node scripts/verify-experiment007c.cjs results/007c-first.json.gz results/007c-second.json.gz --007b results/007b-replay.json.gz --007 results/007-replay.json.gz
```

The new verifier validates current source/artifact hashes, preserved evidence hashes and exact replay. Older source manifests intentionally remain frozen to their earlier implementation, so their all-source verification is not a valid test after intentional 007-C changes; their original artifacts and replay bytes remain unchanged.

## Remaining boundary

Communication, joint evaluation and atomic multi-program publication are now available as engineering contracts. A separately scoped checkpoint must integrate a VM-native joint learner and establish candidate provenance before any scientific Experiment 007 synthesis run. Autonomous topology discovery, recruitment deltas, scientific policy comparisons, sealed transfer and a scientific freeze remain unimplemented or unrun. No next checkpoint is started automatically.
