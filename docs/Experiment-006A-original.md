# ANAM Experiment 006 — Autonomous Algorithm Synthesis

Research date: 2026-11-05. Branch: experiment/006-algorithm-synthesis.

## Result and scientific answer

**006A PASS for bounded communication. 006B BLOCKED on circuit-trial isolation and transactions. 006C BLOCKED by that prerequisite. The synthesis mission has not been achieved.**

Did Anam create a new functional instruction composition inside its virtual substrate after Core disconnection, necessary to solve an unseen problem? **No.** This run executes development-authored communication fixtures, constructs zero candidates, installs zero new programs after freeze, and runs zero sealed tasks. No learning, algorithm discovery, distributed lower bound or meta-learning is claimed.

The immediate bottleneck is missing safe distributed candidate evaluation/commit, upstream of candidate selection. Candidate construction, feedback sufficiency, search budget and ISA expressiveness for synthesis were **not measured**. BLOCKED is an engineering stop, not an empirical learning failure or a proof that safe circuit trials are impossible.

## Prior evidence and work preservation

Read Experiment-005.md, its structured results, and the ISA, VM, scheduler, recruitment/link fabric, Core/environment boundary, snapshots, audit, CLI and tests before implementation. Starting branch experiment/005-distributed-learning had extensive modified and untracked 003B–005 work. Created the requested branch in place without reset, stash, commit, deletion or replacing prior artifacts.

005 remains supplied-template construction and threshold enumeration: 9/9 in-family convergence, 900/900 held-out pairs, 0/3 XOR convergence, retained 91 versus fresh 84 episodes. Its live teacher was acceptance/transcription of development-authored code, not independent invention. These findings are not reinterpreted.

The 005 lesson, results and compressed trace still match their original manifest hashes. All regression suites pass, including 005 public adaptation and XOR failure. A new full 68-case sealed 005 replay was not run; those sealed measurements are not claimed as remeasured.

## 006A architecture and versioned contract

Engine owns transport and metadata instructions; Experiments owns public fixtures/schedules; CLI owns deadlines, cancellation and reporting; tests remain in Anam.Tests. Core is unchanged. No project links, packages or filesystem/network/OS ISA capabilities were added.

SimulationOptions.SpikeProtocolV2 is false by default. V2 caps the entire population at **255 neurons, IDs 0..254**. The pilot allocates 255, programs three and connects two links. ID 255 means environment. This avoids claiming 1,000 addressable units while retaining byte LINK/RECRUIT.

The envelope contains version, source, destination, payload, kind, ushort correlation and inclusive 64-bit logical deadline. The logical wire cost is **15 bytes**: five byte fields, two correlation bytes, eight deadline bytes. No packed wire serializer or CLR object-size claim is made. Scheduling adds tick and sequence metadata; ordering is tick then signed 64-bit sequence. V2 refuses sequence exhaustion.

V2 SEND carries exact bytes, including zero. Conductance gates connectivity rather than scaling payload. V2 SEND does not reinforce links; existing configured end-of-run decay/pruning still applies. Pilot decay/reinforcement are zero. Legacy SEND retains scaling, zero suppression and plasticity.

Additive SOURCE Rn (0x1B) and CORRELATION Rlow Rhigh (0x1C) read metadata. Legacy/scratch execution returns source 255 and correlation zero. Assembler, verifier and immediate-write instruction scanner recognize their widths. Old opcode values and old program semantics remain unchanged.

Environment ScheduleV2 supplies inputs or one-bit feedback, cannot forge a neuronal sender, and validates destination, nonzero correlation, future delivery, deadline, kind, feedback range and queue space. Deadline may be at most 1,024 ticks ahead. Invalid input returns false without machine mutation. There is no arbitrary binary-envelope ingestion API; malformed version/source envelopes cannot be externally injected. Delivery defensively validates internal fields.

### Pairing, duplication and time

Each receiver stores the latest correlation/deadline and a 256-byte sender/kind bitmap. Within an epoch, the first message per (source, kind) is accepted; duplicate payloads, including conflicting ones, are discarded. First arrival defines the epoch deadline; conflicting deadlines are rejected.

Correlations are global work-item IDs supplied by the environment, increasing 1..65535 for one machine lifetime. New epochs supersede incomplete old epochs. Older epochs and wraparound are rejected. Concurrent epochs are not buffered. Reordering across epochs can discard incomplete work by policy; this is not reliable transport.

Within an epoch, sender order may vary freely. The VM receiver uses SOURCE for separate neuron-0/neuron-2 slots and both correlation bytes to clear readiness/presence flags on change. It computes only when both signals are present. There is no host arithmetic or pairing substitute.

Timeout is deadline rejection, not a timer interrupt. Incomplete RAM remains until a new correlation reaches the receiver and VM code clears flags. A completed output is historical latched data. Consumers must check expected correlation, readiness and deadline rather than treating old RAM as fresh output. No retransmission is promised.

The public function is 3*left+right with left in {0,7} and right in {0,11}; asymmetry detects swapping sources. This is explicitly a preauthored hardware fixture, not a synthesis scaffold or sealed task. All programs and links are installed before irreversible Core freeze.

### Resource accounting

Pilot limits: 255 neurons; 256 RAM bytes and 512 code bytes/neuron; 128 instructions/activation; 32 queued events; 128 events/RunUntil; eight links; 4,096 audit entries/machine. At most 255 inboxes cost 67,830 logical state bytes (bitmap+correlation+deadline), excluding managed overhead. RAM capacity is 65,280 bytes; program capacity is 130,560 bytes. Links require endpoint IDs, conductance and age; actual graph size is two, capped at eight. These are simulator bounds, not OS-enforced hard allocation limits.

Input queue overflow returns false; outgoing overflow drops with an audit record. Event/audit exhaustion stops execution. Rejected duplicate deliveries consume the event-processing budget. Rejections may affect audit/counters, never unrelated neuron RAM/code.

The CLI attempts below-normal priority, uses a 30-second deadline/Ctrl+C and runs 28 short cases. Cancellation checks occur before each case and scheduler delivery. Serialization is cancellation-aware; cancellation may leave a partial file, which is not evidence of PASS. CPU-only; no model process, credential access, fallback, GPU inference, system change or long training.

## Measurements and validation

Final build: zero warnings/errors. All 48 individual pre-005 tests, the preserved 005 suite and new 006 suite pass.

| Schedule | Cases | Measured result |
|---|---:|---|
| Ordered | 4/4 | Correct output |
| Reversed | 4/4 | Same output with reversed same-tick sender order |
| Seeded latency | 4/4 | Same output despite arrival delays |
| Duplicate | 4/4 | Duplicate environment inputs and neuronal SEND rejected |
| Missing left | 4/4 | No ready output |
| Missing right | 4/4 | No ready output |
| Expired right transmission | 4/4 | Expired wire delivery rejected; no ready output |

Totals: **28/28**, **1,260 VM instructions**, **92 delivered activations**, **56 transmissions**, **zero faults**. These are CLI case totals, not all test activity. Separate seed-6006 executions have identical compressed trace SHA-256 hashes. CPU utilization/timing was not benchmarked.

Additional tests cover malformed input without snapshot mutation, one-bit feedback, conflicting deadlines, unrelated-neuron RAM isolation, truncated metadata instructions/invalid registers, queue/event exhaustion, cancellation, maximum ID 254, exact digital bytes through fractional-strength links, resynchronization at correlation 255→256 after missing input, old epoch rejection, 65535→1 wrap rejection, population cap and legacy zero suppression.

Complete case traces include initial/final code, RAM, links, queues and inboxes; accepted environment enqueues; sends; accepted/rejected deliveries; and VM activations. CaptureProtocolSnapshot supplements unchanged v1 diagnostic snapshots; it is **not a restoration API**. Traces stream directly to gzip. Initial-code hashes cover both sensory variants and receiver. All origins are development-authored. There are no candidate hashes because no candidates ran.

## 006B engineering blocker and concrete continuation plan

Existing VirtualMachine.TRIAL creates one zero-RAM scratch neuron, suppresses SEND and supplies no LocalHardware. Status denotes execution validity, not semantic reward. Giving it live LocalHardware would expose immediate RECRUIT/LINK changes and live auditing. COMMIT replaces only the issuer's program. Neither path safely evaluates a mutable circuit.

Snapshots are diagnostic exports. There is no validated fork/restore, transaction revision/read set, allocation/edge reservation or atomic multi-neuron publication point. Copying only code/RAM omits protocol deduplication/deadlines, scheduler order, candidate/saved buffers, age/plasticity and reward authority. A distributed trial was therefore not enabled.

These requirements remain **unimplemented and unmeasured**, not passed: VM-authored circuit proposals, distributed scratch execution/task feedback, stale/conflicting commit rejection, distributed truncated/invalid-branch rejection, reward isolation, fork replay equality, trial budget exhaustion, rejected-proposal byte identity and atomic install provenance. Existing single-program tests cannot substitute for them.

Concrete continuation, each stage gated by build and tests:

1. Introduce an internal deep-copy state object including all neuron buffers, links/ages, queue sequence, inboxes, counters and limits. Fork only a declared bounded subgraph. Reject crossing edges/queued events instead of silently dropping them. Test round-trip and deterministic suffix replay.
2. Add a versioned circuit descriptor constructed only through neuron RAM/STAGE-like operations, binding author, base revision, touched neurons/edges and byte hashes. Proposed initial caps: four neurons, eight links, 32 queued events, 16,384 total trial instructions, nesting depth one, one pending proposal/author and 32 candidates. These are proposed, not measured.
3. Run forks through the same VM/scheduler with a separate resource ledger/cancellation deadline. Reject nested trials, charge work to the caller, supply only preregistered public events and scoped training evaluation. No sealed-oracle capability may enter Engine/fork state.
4. Return separate validity, exhaustion and training-score fields. Log author, bytes, revision, links, fork hash and result. Never copy trial reward state to the live network.
5. Validate revisions/read sets and reserve all resources before scheduler-boundary atomic publication. Conflicts/rejection leave live substrate bytes unchanged; attempt logs are separate. Explicitly define accepted RAM/queue reset/preservation so scratch rewards/events cannot leak.
6. Require valid/invalid VM-built proposals and every negative test above, forcing conflicts/exhaustion at allocation/publication boundaries. Only then proceed to public generic construction, followed by sealed 006C if that gate passes.

Phase b/c CLI currently repeats the short A check and emits BLOCKED with exit 2. It does not execute or impersonate B/C. No C lesson, constructor, search, sealed labels, controls, host baseline or causal ablations were run. No benchmark was repaired after observing sealed results.

## Reproduction and artifacts

~~~powershell
Set-Location D:\02_DEV\GIT\Anam
dotnet build Anam.sln -m:1
dotnet run --project tests/Anam.Tests --no-build
dotnet run --project src/Anam.Cli --no-build -- --experiment 6 --phase a --seed 6006 --report docs/Experiment-006-results.json
dotnet run --project src/Anam.Cli --no-build -- --experiment 6 --phase a --seed 6006 --report results/experiment-006-replay-results.json
# Expected exit 2; gate checks only, no synthesis or sealed execution:
dotnet run --project src/Anam.Cli --no-build -- --experiment 6 --phase b --seed 6006 --report results/experiment-006b-results.json
dotnet run --project src/Anam.Cli --no-build -- --experiment 6 --phase c --seed 6006 --report results/experiment-006c-results.json
~~~

Experiment 6 defaults to 255 neurons, rejects explicit alternatives and accepts only provider reference. Legacy CLI defaults/arguments remain intact.

- Experiment-006-results.json: A measurements, explicit B/C blockers, origin and initial program hashes.
- Experiment-006-traces.json.gz: complete 28-case trace, streamed compressed.
- Experiment-006-manifest.json: source/project/artifact SHA-256, replay comparison, original-005 artifact verification and exact changed-source list. Excludes itself.

## Changed sources and compatibility

Modified:
- src/Anam.Engine/SpikeEvent.cs: optional internal envelope.
- src/Anam.Engine/SimulationOptions.cs: opt-in cap; false omitted from JSON to preserve legacy snapshots.
- src/Anam.Engine/OpCode.cs: additive metadata opcodes.
- src/Anam.Engine/BytecodeAssembler.cs, BytecodeVerifier.cs, Neuron.cs: encoding/validation/widths.
- src/Anam.Engine/VirtualMachine.cs: optional metadata and reads.
- src/Anam.Engine/NeuralMachine.cs: v2 dispatch; legacy path unchanged.
- src/Anam.Engine/NeuralEnvironmentPort.cs: explicit validated inputs.
- src/Anam.Cli/CliOptions.cs, Program.cs: experiment-6-only options/dispatch.
- tests/Anam.Tests/Program.cs: append new suite after preserved suites.

Added:
- src/Anam.Engine/SpikeEnvelopeV2.cs, SpikeInboxV2.cs, SpikeInboxSnapshotV2.cs, ProtocolSnapshotV2.cs: bounded state/contracts.
- src/Anam.Engine/NeuralMachine.ProtocolV2.cs: cohesive protocol partial type.
- src/Anam.Experiments/Experiment006Fixture.cs, Experiment006Case.cs, Experiment006Runner.cs: public fixture/evidence/pilot.
- src/Anam.Cli/Experiment006Command.cs: bounded command, compressed reporting and gates.
- tests/Anam.Tests/Experiment006Tests.cs: regression suite.

006 changed no Core, solution/project or prior experiment implementation. Git diff includes substantial pre-existing work; the manifest distinguishes the 006 sources.

Remaining risks: temporal validity of latched outputs, first-arrival duplicate policy, one epoch at a time, no wrap/retransmission, managed overhead, partial cancelled artifacts, absent circuit isolation/atomic commit and no evidence about novel-program usefulness. Every initial computation here was supplied by the development session.
