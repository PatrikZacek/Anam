# Experiment 007-F-C1 architecture

Version: `007FC1-engineering-v1`. Opt-in engineering integration, not a scientific freeze.

The neuron still constructs candidate genomes, decodes bytes, chooses archive replacements and calls the existing atomic publication instructions. A synthetic astrocyte is a separate local regulatory cell. It has no VM, program reference, bytecode emitter, circuit access or publication capability. This is a small computational abstraction, not a physiological astrocyte simulation.

## Ownership and information boundary

The eight existing neurons and four sensory edges remain unchanged. Domain 0 owns regulation for endpoint 1 and its incident edges 0→1 and 2→1. Domain 1 owns endpoint 4 and edges 0→4 and 2→4. Neither domain consumes the other endpoint's output values. Readiness and four actual output bytes form a local observation. Activation means a completed, ready local response during the current trial, not an estimate of biological firing rate.

`GlialDomain` receives only `GlialObservation`: endpoint, candidate episode identity, readiness, local activity, local behavior, changed-endpoint bitmap, learner-visible aggregate score and the corresponding archived reference's previously exposed score. There are no labels, genome tokens, opcode identities, expected outputs, correctness bits or held-out information in this type. Missing/invalid observations cannot earn credit. The adapter reads VM RAM, never `TrainingScore`, `Correct` or private training labels. It copies an already recorded program hash into diagnostic provenance, outside the cell update.

The adapter compares VM-authored candidate tokens with the selected archived parent to identify controlled interventions. Substitution, intra-endpoint reordering and whole-endpoint donation affect at most one endpoint; no-ops receive a zero changed bitmap. Restarts have no controlled reference. A positive score difference is eligible only when exactly the associated endpoint changed. This is conditional circuit credit, never proof of individual correctness. Both-endpoint changes and unchanged joint scores provide no such credit. Reference candidate identity, unchanged endpoint and its staged program SHA256 are recorded. `CircuitTrainingRevision` exposes only an opaque counter; the session rejects changes after its first candidate so stale reference scores cannot silently be compared under different input conditions.

## Exact cell layout and rules

Each cell owns a fixed 16-byte array. Multibyte fields are little-endian.

| Byte | Meaning |
|---|---|
| 0 | Rule version, 1 |
| 1 | Domain ID, 0 or 1 |
| 2 | Endpoint, 1 or 4 |
| 3 | Eligibility, saturating 0..15 |
| 4 | Stability, 0..8 |
| 5 | Remaining hard lease, 0..8 candidate updates |
| 6..7 | Saturating valid-local-activity counter |
| 8..11 | Last eligible four-byte local behavior signature |
| 12..13 | Candidate identity, 0 initially, then 1..256 |
| 14 | Signature validity |
| 15 | Reserved zero |

Eight additional logical bytes per cell reserve immutable ownership/topology/rule configuration. Total cell allocation is 48 bytes for two cells. There is no stored candidate program or second host archive.

Rules, chosen for neutral mechanism validation rather than task success:

1. Each candidate update decrements positive eligibility and stability by one, except in the explicit decay ablation. The hard lease always decrements, including in that ablation.
2. A valid local observation increments the activity counter. If no hard lease remains, or a different candidate earns new conditional credit, the trace may associate with that candidate. A new candidate resets eligibility/stability. Valid activity adds one eligibility point; a new or first local behavior adds one more.
3. A different candidate with valid local activity, exactly one associated endpoint changed and positive conditional aggregate improvement receives six additional eligibility points, stability 8 and hard lease 8. Repeating the same identity cannot renew its lease.
4. Protect requires eligibility at least 3, positive stability and positive lease. Otherwise advice is neutral; a transition out of protection emits release. With the initial activity/novelty contribution and normal decay, eligibility can end protection before the eight-update hard limit. Novelty or activity alone never gives stability.
5. An unrelated candidate cannot refresh an existing protected trace. Nonlocal inputs are rejected without mutation. All scalar inputs and restored state are range checked.

This remains a retention heuristic. Its architectural distinction is an independently bounded, local, activity-dependent state machine with decay and replay, separated from VM synthesis and archive decisions. The causal fixture changes cell activity/advice and observes different VM retention and child bytes. No claim about biological learning follows.

## Learner RAM feasibility map

The 007-F-B layout was rechecked against the actual sources. No neuron RAM or ISA expansion is used.

| RAM | Use |
|---|---|
| 0..131 | Candidate frame |
| 132..137 | Initialization, systematic carry, done flag, two-byte attempt counter, best score |
| 138..143 | Six current canonical genome tokens |
| 144..151 | Exposed score, trial validity, decoder/draw scratch |
| 152..159 | Operator, parent, donor, position, occupancy, destination, eviction and recency pointers |
| 160..170 | Generator draws, then staging descriptor |
| 171..176 | Archive A genome |
| 177..184 | Archive A actual behavior |
| 185; 186..187 | Archive A exposed score; birth identity |
| 188..193 | Archive B genome |
| 194..199, 244..245 | Archive B actual behavior |
| 246; 247..248 | Archive B exposed score; birth identity |
| 200..243 | Unchanged version-2 behavior response, four-byte header plus eight five-byte rows |
| 249 | Bounded advice packet, 0..7 |
| 250..251 | VM-decoded protection bits for records A/B |
| 252 | Current-candidate admission advice |
| 253 | Trial/retention phase |
| 254..255 | Still unused |

Each existing archive record remains 17 bytes: six tokens, eight observation bytes, score and two-byte birth. A domain protects a fragment by protecting its containing record; the other fragment in that record is retained incidentally. Two desired fragments in one record require only one protection bit. Different records remain independently available. There are no four additional joint genomes.

## Tripartite execution and VM decisions

`Experiment007FC1Session.Create` is explicit opt-in. Existing factories and defaults remain untouched. Control A calls the unchanged historical FA factory/compiler. B/C/D use the same versioned compiler and the unchanged `007FA-rotadd6-v1` random emitter and canonical decoder.

The first wake constructs and trials a candidate. A valid trial halts at the retention boundary. The adapter supplies one bounded advice spike through existing v3 input. The second activation reads it with `READ`, then performs retention and publication. Invalid trials still consume an attempt and decay the cells, without a hidden retry. This additional activation is visible work, not a free VM operation.

Advice bits are record A protection (1), record B protection (2), and current candidate admission advice (4). `GlialSignal.EncodeForArchive` binds candidate identity to current VM archive birth IDs. A stale lease cannot transfer to a reused slot. The two domain packets are OR-combined; the VM interprets the result. The cell never writes RAM, changes a synapse or calls CCOMMIT.

Shared B/C/D endpoint admission skips an eviction when both candidate endpoint token triples are already represented at their respective endpoints across the two full archive records. Current-candidate advice may override that filter. Otherwise the existing Recency/Fitness/Behavior policy selects admission and eviction. A protected proposed victim redirects replacement to the other unprotected record; if both are protected, admission is skipped. Ties retain the existing policy's deterministic ordering. This is bounded refusal, not capacity growth.

The shared VM operator copies the selected donor's entire three-token endpoint into the VM-selected parent genome. Parent/donor can be the same record. Byte decoding, STAGE, CBEGIN, CTRIAL and CCOMMIT remain VM instructions using unchanged validation. Compact VM archive-copy loops recover code space without changing the physical archive layout. Policy sizes at engineering seed 12345 are Recency 3758, Fitness 3782 and Behavior 4051 bytes, all below 4096.

## Controls, snapshots and resources

A: historical whole-pair retention/composition. B: endpoint-aware admission and whole-endpoint recombination with reserved inactive cells. C: identical B machinery with active local modulation. D: identical cell updates to C but zero emitted advice. All allocate the same cell and diagnostic capacity. Zero eligibility, activity-only and disabled-decay modes are explicit; reward without local association cannot protect. Disabled feedback, editing and recombination use the existing mechanisms. Swapping complete domain signals before OR aggregation is algebraically inert in this version, so it is not presented as an informative causal ablation. A future directed donor-selection signal would need a separately tested swap control.

Use `session.CaptureCheckpoint()` and invoke the returned restoration factory. It captures the machine checkpoint, both detached cell arrays, mode, episode/revision counters and bounded diagnostics. Restorations do not alias mutable state. Checkpointing only `session.Machine` intentionally captures only the computational subsystem and is insufficient to replay a glial session. There is no checkpoint during an open retention phase.

Mutable neuron RAM remains 2048 bytes. Additional modeled persistent state is 48 cell bytes plus 16 session bytes, giving 2112 bytes across those categories. The new diagnostic reservation is separately charged as 512 records × 128 logical bytes = 65536 bytes. The canonical diagnostic bound uses fixed-size IDs, hashes, state bytes and finite reason codes; CLR records and JSON strings are not 128-byte allocations. All controls reserve these same categories. Relative to the unchanged legacy machine ledger, the explicit modeled increase is **65600 bytes including diagnostic capacity**, or **64 bytes excluding diagnostics**. Original program, synaptic, communication, pending-event and transaction capacities remain separately charged under the existing ledger; the 262144-byte snapshot/fork cap is unchanged. These overlapping capacity categories must not be summed as if they were all disjoint live allocations.

VM instructions are measured through machine statistics and per-child deltas. A complete C1 attempt can use two existing 8192-instruction activations; candidate generation/trial stays in the first and the trial cap stays 4096. B/C/D have identical phase and candidate budgets. A remains the historical architectural reference, so equal attempts do not imply equal work. Host cell updates are counted separately, at most 512 per 256-attempt episode; they are never called VM instructions. Total process CPU, cumulative CLR allocation and peak working set are reported independently. CLR allocation includes audit serialization and verification and can exceed peak live memory substantially.

The audit is diagnostic-only and bounded. Each cell record contains permitted inputs, before/after state, identity-bound advice, control-suppressed advice, reference identity and unchanged endpoint hash when applicable. Domain IDs resolve to the fixed incident-edge map above. Each tested VM child records parent/donor identities, selected endpoint, six tokens, actual VM RAM-write instruction offsets and values, staged programs/hashes, joint trial validity/exposed reward, commit decision and installed hashes. Cell transitions can be reconstructed from their permitted inputs alone. Archive effects can be reconstructed from the VM trace and identity-bound advice.

Remaining simplifications include two fixed domains, fixed topology, candidate-clock decay, byte-valued signals, one retained trace per domain, archive-record co-retention, sparse joint feedback and no direct synaptic regulation. This does not model calcium dynamics, metabolism, morphology, physiological timescales or autonomous topology formation.
