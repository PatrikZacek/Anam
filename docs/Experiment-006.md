# ANAM Experiment 006 — Autonomous Algorithm Synthesis

Research date: 2026-11-05. Repository: D:\02_DEV\GIT\Anam. Branch: experiment/006-algorithm-synthesis.

## Outcome and direct answer

**006A PASS. 006B PASS within the bounded closed-circuit protocol below. 006C FAIL at the preregistered public synthesis gate. No sealed tasks were generated.**

Did Anam create a new functional instruction composition inside its own virtual substrate after Core disconnection, and was it necessary to solve an unseen problem? **No, not as a successful solution.** VM instructions did construct different opcode/operand/branch sequences, trial them and select/install improvements. However, the installed programs remained trivial constant-one or copy-left strategies, scoring only 12/16 discriminating public held-out pairs. No unseen sealed problem was solved. Structural novelty and ablation degradation do not turn incomplete behavior into success.

The earlier report stopped prematurely after 006A. That stop is superseded: circuit snapshots, isolation, resource accounting, conflict checks and atomic code/topology publication are now implemented and tested. Original A-only artifacts are retained under Experiment-006A-original-*; they record the earlier incomplete state, not the current status. The first actual C pilot is preserved under Experiment-006C-first-pilot-*.

## Evidence, boundaries and provenance

Reviewed Experiment-005.md, its structured measurements and relevant Engine/Core/Experiments/CLI/tests before implementation. The requested branch was created without resetting, stashing, discarding or committing the pre-existing uncommitted work. Continued on that branch. Git diff includes earlier experiments; the manifest separately identifies every 006 source file.

005 remains a supplied-template/threshold-search result: 9/9 in-family tasks and 900/900 held-out pairs, XOR 0/3, retained 91 versus fresh 84 episodes. Its live Codex interaction was acceptance/transcription of development-authored code, not independent invention. The original 005 lesson/results/compressed trace hashes still match the original manifest. All prior regression suites pass. No new full 68-case sealed 005 run was performed or claimed.

006 made **zero live teacher calls**. Origins:
- A: development-authored communication example.
- B: development-authored literal-byte construction fixture for hardware acceptance; not algorithm synthesis.
- C: development-authored generic constructor, mutation vocabulary, recurrence, selection rule and neutral I/O frame; not independently invented teaching.
- Runtime learner candidates: bytes constructed by neuron CONST/STR/STI, STAGE and CBEGIN after Core freeze.
- Host baseline: separately generated C# search candidates used only in independent analysis machines; never supplied to any learner.
- Host environment: sensory inputs, private training labels, aggregate training score, held-out labels and reporting.

Each C trace contains exact initial programs and aggregate initial-library digest, candidate bytes/raw SHA-256, descriptor bytes, author/PC, snapshot hashes, fork outputs/validity/feedback, commit records and final programs. The library digest is SHA-256 of JSON-encoded initial program hex strings plus the neutral frame hex. Candidate and installed-program digests are SHA-256 of raw bytecode.

## 006A: explicit bounded communication

Legacy behavior remains default. Opt-in SpikeProtocolV2 caps the population at 255, IDs 0..254; 255 denotes the environment. A allocates 255 and programs three; B/C allocate eight and normally program four. No 1,000-addressable-neuron claim is made for 006.

A v2 envelope carries version, source, destination, byte payload, kind, ushort correlation and inclusive long logical deadline: 15 logical wire bytes, plus scheduler tick/sequence metadata. This is logical accounting, not a packed serializer or CLR object-size claim. SOURCE and CORRELATION are additive opcodes. Legacy metadata reads return source 255/correlation zero; old opcode values and SEND semantics remain unchanged.

V2 SEND transmits exact bytes including zero. Conductance gates connectivity without scaling payload. Transmission does not reinforce links; configured end-of-run decay/pruning remains. All 006 runs set implicit decay/reinforcement to zero.

Each receiver keeps one latest correlation/deadline and a 256-byte sender/kind bitmap. First message per source/kind wins; duplicates, older epochs, deadline conflicts and expired messages are rejected. Correlations increase 1..65535 with no wrap. New epochs supersede incomplete older work. This is at-most-once delivery within an epoch, not reliable retransmission or concurrent-epoch buffering.

The VM receiver pairs by source and both correlation bytes. Missing/expired pairs create no ready result. Timeout is rejection at delivery, not an interrupt clearing RAM. Completed output is latched historical data: consumers must check expected correlation/readiness/deadline. A new epoch causes VM code to clear presence flags.

Environment ScheduleV2 cannot forge neuronal sender identity; malformed target, zero correlation, expired/overlong timing, invalid kind, non-bit feedback or full queue returns false without machine mutation. Internal wire metadata is also checked at delivery. No arbitrary binary-envelope ingestion API exists.

A measures 3*left+right for left {0,7}, right {0,11}. Ordered, reversed, seeded-latency, duplicated, missing-left, missing-right and expired-right schedules each pass four cases: **28/28**, **1,260 instructions**, **92 delivered activations**, **56 transmissions**, **zero VM faults**. It claims no learning.

A limits: 512 code bytes/256 RAM bytes per unit, 128 instructions/event, 32 pending events, 128 events/run, eight links, 4,096 audit records. Inbox logical storage is at most 255*(256+2+8)=67,830 bytes, excluding managed overhead. Tests also cover highest ID 254, fractional-strength exact payloads, correlation 255→256, wrap rejection, cancellation and legacy zero suppression.

## 006B: actual isolated circuit trials and atomic commits

### VM protocol

The existing single-program TRIAL remains unchanged. New opt-in instructions:
- CBEGIN addressReg lengthReg statusReg: copies a descriptor from the author's private RAM and its STAGE candidate; prepares a private snapshot.
- CTRIAL validityReg scoreReg: evaluates a proposal once; returns execution validity separately from aggregate training score.
- CCOMMIT statusReg: publishes a valid, non-stale proposal.
- CABORT: discards a proposal.
- LDI/STI: bounded indirect private-RAM access, also enabling generic C construction.

Descriptor v1 is [version, memberCount, member IDs..., programTarget, edgeCount, source/target/strength triples...]. Program target 255 means topology-only; strength zero removes a link. Up to one program and multiple links change per proposal. The proposer is outside the declared circuit, so publishing cannot invalidate its currently executing instruction stream. Output neuron is fixed by the pre-freeze hardware contract, not chosen by candidate fitness.

CBEGIN requires a closed, quiescent subgraph: crossing links and pending member events are rejected. This explicit restriction avoids pretending to support arbitrary connected live-network transactions. Descriptors, targets, bounds, duplicate edges, bytecode and branch boundaries are validated. Code/structure permissions are independently enforced.

### State isolation and execution

Internal deep copies preserve programs, RAM, staged/saved code, pin/activity metadata, conductance/ages, queue ordering and envelopes, protocol inboxes and change versions. Forks retain original neuron IDs. General cloning copies queues; accepted proposals currently require the scope queue to be empty. No unvalidated public snapshot-import API was added.

Trial execution uses the same NeuralMachine scheduler and VirtualMachine, source-aware spikes and activation instruction limit. Runtime capabilities are restricted to declared members. Nested circuit operations and legacy scratch TRIAL fault in a fork. The public training batch is copied and versioned; a fork has no teacher or sealed-label authority. It receives only public stimulus inputs. Expected labels stay in the host training scorer.

Every sample starts from a fresh copy of the prepared base, applies the proposal and runs twice. Full output/state/work/trace equality is required. A replay mismatch rejects the trial. Correctness requires designated output RAM[0], readiness RAM[1], and matching new correlation in RAM[2..3]. Valid execution is independently reported even for an incorrect output.

All fork/replay instructions are charged to the caller's current activation. Limits apply across both replays and every training sample, not separately per sample. Invalid candidates also consume candidate budget. Each proposal can be trialed once, preventing repeated CTRIAL from bypassing the candidate cap.

### Publication and conflict checks

Snapshots include monotonic per-neuron change versions and complete scoped state hashes. Input enqueue, activation and relevant mutations invalidate affected scopes. Any training-batch update invalidates earlier results. Commit rechecks both training revision and scoped state; it also rechecks global link capacity.

All replacement neuron/graph/inbox objects are allocated before publication. The synchronous single-thread scheduler performs the publication without callbacks or observable intermediate events. The author's executing neuron is excluded from the modified scope. This is atomic under the existing single-thread API contract, not a new thread-safe concurrent API.

Only proposed program/link changes are imported. Replacing the target resets its RAM/code buffers and removes its inbox; other members retain live state. **No trial RAM, queued spikes, protocol inboxes, counters or reward state are imported.** Commit and every descriptor include author, instruction offset, candidate bytes/hash and proposed topology in the audit.

Rejected trials leave the scoped state byte-identical, including RAM, code buffers, links, queues and inboxes. Additional tests isolate CTRIAL itself and verify all live neurons' program/RAM/code-buffer/link data, including the issuer, remain identical for valid and VM-faulting trials. Ordinary input delivery changes scheduler/activity metadata; explicit author instructions may store returned status. Thus whole-machine telemetry is not incorrectly described as byte-identical.

### Bounds and acceptance measurements

B/C: eight allocated units, 256 RAM bytes/unit, up to 4,096 bytes for the generic learner program, 8,192 instructions per live activation including charged trial work, 32 pending events, 128 events/run, 16 live links and 100,000 live audit records.

Per trial: four members, eight links, 255 candidate bytes, 64 lifetime candidate attempts, four open proposals, 4,096 combined instructions, 128 combined events, 32 pending events, at most 16 outputs, 256 audit records/replay, eight logical ticks/sample, depth one, and 262,144 logical bytes for snapshots/working copies including global publication storage. Pilot uses four outputs and two replays each. Evidence is additionally bounded by candidate/output/audit ceilings. Managed overhead is not an OS hard allocation cap.

Public B demonstration:
- VM constructs an invalid branch proposal; rejection preserves the circuit and publishes nothing.
- VM constructs the supplied valid receiver plus two links; trial score is 4/4, consuming **472 instructions and 32 events** across eight executions.
- A subsequent CCOMMIT installs code and both links; live receiver RAM remains zero and has no copied trial inbox/queue.
- Independent complete runs reproduce exactly.

Tests cover malformed/truncated bytecode and descriptors; branches into operands; nested trials; stale member state; training revision changes; competing authors; global link-capacity conflicts; feedback hiding/deep-copy isolation; replay divergence guard; instruction/event/queue/audit/memory/member/program/link/output/candidate/open-proposal caps; repeated-trial refusal; topology-only commits; permissions and frozen-Core reconfiguration. The divergence test injects a changed detached result into the actual replay comparator; normal executions are deterministic.

## 006C: preregistered generic program search

Experiment-006C-preregistration.md was written before the first constructor test/pilot. No vocabulary, seed, data, stopping criterion, candidate budget or sealed gate was changed after observing results.

The fixed frame pairs two sources/correlations, loads independently sensed predicates input>127 into R0/R1, initializes R2=0/R3=1, and stores R2 as the result. **Three four-byte computation cells initially contain only NOPs.** They are the editable program region; target-specific Boolean composition is absent.

The general vocabulary is NOP/MOV/ADD/SUB/GT/CONST/JZ/JMP. Operation types, register operands, constants, order and branch destinations vary. Branches can address any cell or the output epilogue. A supplied byte recurrence produces four generic draws per cell:
(a,b) → (b,(a+b+1) mod 256), with quotients by 32 for operation and 64 for operands. VM instructions perform the recurrence, dispatch encoding, indirect RAM writes, STAGE, CBEGIN, CTRIAL and conditional CCOMMIT.

The learner accepts strictly higher aggregate training score and stops at 4/4; otherwise it continues up to 64 attempts. Feedback affects acceptance/stopping. The proposal-generation rule itself is fixed and does not learn. This is search within a supplied finite vocabulary, not discovery of search rules or meta-learning.

Training is {0,128} squared, with score 0..4 for public OR. Held-out inputs are {1,127,129,255} squared: 16 disjoint raw pairs, both sides of the sensor threshold, every predicate pattern and counterexamples for constants/copy-input. Training already covers all Boolean patterns; held-out testing concerns raw-input/predicate transfer, not unseen Boolean combinations.

Every machine freezes Core before training. The learner receives raw sensory events and only aggregate training correctness/validity, never task mask or held-out labels. One computing neuron can solve this benchmark; no strict distributed lower bound is claimed.

### Public measurements

| Seed | Attempts / unique bytes | Executable structures | Valid attempts | Commits | Held-out | Neutral-cell ablation | Trial instructions | Total VM instructions |
|---|---:|---:|---:|---:|---:|---:|---:|---:|
| 6006 | 64 / 32 | 24 | 48 | 2 | 12/16 | 4/16 | 91,040 | 120,685 |
| 6007 | 64 / 32 | 21 | 42 | 2 | 12/16 | 4/16 | 112,368 | 142,011 |
| 6008 | 64 / 32 | 22 | 44 | 2 | 12/16 | 4/16 | 105,416 | 135,001 |

Each full run creates two links and retains them. There are no live constructor VM faults or held-out code/topology mutations. Candidate VM failures number 16, 22 and 20; their full fault traces remain in the compressed evidence. The last accepted training score is **3/4**, not success.

Final editable sequences (padding NOPs omitted):
- Seed 6006: MOV R1,R2; CONST R2,1; MOV R0,R1 → constant one.
- Seed 6007: ADD R2,R3; GT R1,R3,R0; NOP → constant one, since R3 starts at one.
- Seed 6008: JMP to third cell; [unexecuted MOV R2,R3]; ADD R2,R0 → copy left predicate.

These programs differ structurally from the neutral frame and were selected/installed by VM instructions. They are nevertheless trivial failed solutions. The summary's NewComposition field denotes structural novelty only. It is not semantic success. Ablating the computation cells degrades 12/16 to 4/16, but degraded partial behavior does not satisfy the primary criterion.

### Controls and baseline

Across all three public seeds:
- Full: 12/16 per seed, two commits, two links.
- No code modification: 0/16, no commits.
- No structural plasticity: 0/16, no commits.
- No feedback: still constructs/trials 64 proposals but receives zero score; 0/16 and no commits.
- Teacher-only initial scaffold: 0/16, zero proposals.
- Separate conventional search: 64 attempts per seed, best 3/4 training and 12/16 evaluation, exactly matching the full condition's search outcome and trial instruction totals.

Conditions share candidate/evaluation ceilings, tasks and initial scaffold; actual work differs when permissions reject proposals or teacher-only performs no search. These controls begin with an inert, disconnected receiver and are not comparisons against a precompiled conventional solution. Baseline generation/selection is C#, but evaluation uses separate analysis-only fixtures and the same circuit-trial hardware/budgets; its chosen bytes never enter a learning run. Tests independently compare VM-generated candidates with the baseline sequence. Constructor overhead is excluded from baseline trial-work totals.

### Gate, failure and diagnosis

The preregistered gate requires a full public seed with two materially distinct executable structures, an installed new structure, **16/16 held-out correctness**, and code-ablation degradation. All seeds fail correctness. **No sealed target was generated**, so AND/OR/XOR/XNOR sealed comparisons remain unrun. The complete generic sealed path is gated in code; it freezes every condition before choosing a truth-table mask. That path has not been experimentally validated here.

The central bottleneck is the **candidate sampling policy**, not communication or missing trial mechanics. Each seed produces only 32 unique candidate byte sequences in 64 attempts: the second half repeats the first. Increasing the budget with this unchanged recurrence would repeat the same cycle. The finite sample never supplies the correct OR composition. Scalar feedback distinguishes 3/4 from 4/4 and selects improvements correctly; the conventional baseline stalls identically. ISA/vocabulary expressiveness is not the apparent limit: addition followed by comparison against zero can represent OR. No such repair was inserted into the learner.

The follow-up should preregister a broader-period generic sampler or systematic grammar traversal and rerun public gates as a new measurement. This report does not increase the budget, change the benchmark or inject a successful solution to convert this failure into PASS.

## Validation, resources and integrity

Final build succeeds with zero warnings/errors. All 48 pre-005 individual tests, the preserved 005 suite and new 006A/B/C mechanics suites pass. A/B CLI exit 0; C exits **2 for scientific FAIL**, not a crash. Two final C runs produce identical compressed trace hashes; CPU/working-set metrics are kept out of deterministic traces.

Measured through evaluation, before final serialization: **1187.5 ms process CPU**, **81,555,456 bytes peak working set**. The CLI uses below-normal priority where allowed, Ctrl+C cancellation and a 60-second deadline. Case/activation loops check cancellation. Simulator and evidence caps are explicit; memory accounting is logical, not OS-enforced. Cancellation can leave incomplete/missing output files and is not evidence of PASS.

Trace JSON is streamed directly to gzip, not built as a second giant JSON string. Final complete trace is about 21 MB uncompressed and under 0.5 MB compressed. It contains 28 A cases, two B cases, 15 public C condition/seed cases and three read-only baseline records. No ~100 MB prior report was expanded into memory.

After the first public outcome, changes were limited to preserving trial failure reasons after CABORT, resource accounting for publication storage, stronger negative tests and reporting metrics. Scientific case metrics, accepted code hashes, candidate counts and outcomes match the preserved first pilot exactly. No sealed tests were observed or modified.

## Reproduction

~~~powershell
Set-Location D:\02_DEV\GIT\Anam
dotnet build Anam.sln -m:1
dotnet run --project tests/Anam.Tests --no-build
dotnet run --project src/Anam.Cli --no-build -- --experiment 6 --phase a --seed 6006 --report results/experiment-006a-results.json
dotnet run --project src/Anam.Cli --no-build -- --experiment 6 --phase b --seed 6006 --report results/experiment-006b-results.json
# Expected exit 2: measured negative scientific result
dotnet run --project src/Anam.Cli --no-build -- --experiment 6 --phase c --seed 6006 --report docs/Experiment-006-results.json
dotnet run --project src/Anam.Cli --no-build -- --experiment 6 --phase c --seed 6006 --report results/experiment-006-replay-results.json
~~~

Experiment 6 accepts provider reference only. Its CLI compatibility argument defaults to/requires 255; A allocates 255, while B/C use an explicitly fixed eight-unit machine (snapshots report actual population). Existing 001–005 arguments, opcode meanings and default simulation behavior are preserved.

Artifacts in D:\02_DEV\GIT\Anam\docs:
- Experiment-006.md: this current report.
- Experiment-006-results.json: compact measurements and exact origin labels.
- Experiment-006-traces.json.gz: complete final trace.
- Experiment-006-manifest.json: source/project/artifact SHA-256, replay/first-pilot comparisons, prior-005 artifact verification and exact changed-source list.
- Experiment-006C-preregistration.md: pre-run design.
- Experiment-006A-original-* and Experiment-006C-first-pilot-*: preserved earlier evidence, not current status.

## Changed source files and compatibility decisions

- src/Anam.Cli/CliOptions.cs
- src/Anam.Cli/Experiment006Command.cs
- src/Anam.Cli/Program.cs
- src/Anam.Engine/BytecodeAssembler.cs
- src/Anam.Engine/BytecodeVerifier.cs
- src/Anam.Engine/CircuitAttempt.cs
- src/Anam.Engine/CircuitEvaluation.cs
- src/Anam.Engine/CircuitLinkEdit.cs
- src/Anam.Engine/CircuitProposal.cs
- src/Anam.Engine/CircuitReplayVerifier.cs
- src/Anam.Engine/CircuitStateSnapshot.cs
- src/Anam.Engine/CircuitTrainingCase.cs
- src/Anam.Engine/CircuitTrainingInput.cs
- src/Anam.Engine/CircuitTrialLimits.cs
- src/Anam.Engine/CircuitTrialOutcome.cs
- src/Anam.Engine/CorePort.cs
- src/Anam.Engine/LocalHardware.cs
- src/Anam.Engine/NeuralEnvironmentPort.cs
- src/Anam.Engine/NeuralMachine.CircuitProposals.cs
- src/Anam.Engine/NeuralMachine.CircuitState.cs
- src/Anam.Engine/NeuralMachine.CircuitTrials.cs
- src/Anam.Engine/NeuralMachine.ProtocolV2.cs
- src/Anam.Engine/NeuralMachine.cs
- src/Anam.Engine/Neuron.cs
- src/Anam.Engine/OpCode.cs
- src/Anam.Engine/ProtocolSnapshotV2.cs
- src/Anam.Engine/SimulationOptions.cs
- src/Anam.Engine/SpikeEnvelopeV2.cs
- src/Anam.Engine/SpikeEvent.cs
- src/Anam.Engine/SpikeInboxSnapshotV2.cs
- src/Anam.Engine/SpikeInboxV2.cs
- src/Anam.Engine/SynapticFabric.cs
- src/Anam.Engine/VirtualMachine.cs
- src/Anam.Experiments/Experiment006BCase.cs
- src/Anam.Experiments/Experiment006BRunner.cs
- src/Anam.Experiments/Experiment006BaselineCandidate.cs
- src/Anam.Experiments/Experiment006BaselineResult.cs
- src/Anam.Experiments/Experiment006Case.cs
- src/Anam.Experiments/Experiment006CircuitFixture.cs
- src/Anam.Experiments/Experiment006Fixture.cs
- src/Anam.Experiments/Experiment006Runner.cs
- src/Anam.Experiments/Experiment006SearchBaseline.cs
- src/Anam.Experiments/Experiment006SynthesisCase.cs
- src/Anam.Experiments/Experiment006SynthesisReport.cs
- src/Anam.Experiments/Experiment006SynthesisRunner.cs
- src/Anam.Experiments/Experiment006SynthesisScaffold.cs
- src/Anam.Experiments/Experiment006Task.cs
- tests/Anam.Tests/Experiment006CircuitTests.cs
- tests/Anam.Tests/Experiment006SynthesisTests.cs
- tests/Anam.Tests/Experiment006Tests.cs
- tests/Anam.Tests/Program.cs

Engine owns mechanics/snapshots/transactions; Core programming boundary remains irreversibly frozen; Experiments owns public curriculum/generation/evaluation and isolated analysis; CLI owns reporting/deadlines; Tests owns assertions. No project/solution linkage, package, external API-key transport, native-pointer/OS/file/network ISA capability or GPU inference was introduced.

Remaining limitations: closed and quiescent trial scopes only; one target program per proposal; synchronous single-thread atomicity; no cross-epoch reliable delivery or correlation wrap; retained output requires correlation/readiness checks; logical rather than OS memory enforcement; a weak finite candidate sampler; no successful sealed synthesis; no meta-learning or proven distributed necessity. These limitations are part of the result, not hidden PASS qualifications.
