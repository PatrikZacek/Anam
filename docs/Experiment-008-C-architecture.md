# Experiment 008-C — context-dependent local plasticity

Status: **C1_FAIL; C2_NOT_RUN**. This is an engineering implementation and failed feasibility gate, not a scientific freeze or a confirmatory result. Base branch: `experiment/008b-sequence-learning-validation`; new branch: `experiment/008c-context-dependent-learning`; base HEAD: `b95cc46bf76fda93f14dbc0e607e29797cbd26d6`. The starting checkout was clean. Existing tracked files remain byte-for-byte unchanged.

## Evidence and scope

Reviewed Experiments 004, 005, 008-A engineering/architecture, and 008-B report/preregistration/reproduction against actual source. The earlier work establishes bounded local adaptation, not autonomous rule discovery. The 008-B source freeze has 244 matching entries. The C1 preservation record additionally verifies 145 historical preimage entries and 16 manifest artifacts, for 405 checks; duplicate paths across inventories are not independent artifacts.

The new code resides in the existing Anam.Experiments project and uses Anam.Engine through its existing ProjectReference. The executable test project is `tests/Anam.ContextLearning.Tests`, referencing Anam.Experiments; it is built explicitly to preserve the frozen solution file. No linked source, new ISA, central synthesis system, host learning dictionary, or target-solution program was added. The earlier experiment paths remain opt-in and unchanged.

## Eight-neuron allocation

| Neuron | Role | Routes |
|---|---|---|
| 0 | Cue X sensory relay | 3 |
| 1 | Cue Y sensory relay | 4 |
| 2 | Real environmental outcome relay | 3, 4 |
| 3 | Adaptive owner for the X interface | 5 |
| 4 | Adaptive owner for the Y interface | 5 |
| 5 | Readout, with no feedback | None |
| 6 | Context sensory relay, payload 1=A or 2=B | 3, 4 |
| 7 | Reserved, unprogrammed | None |

The eight links fit the inherited 16-link cap. Seven neurons are programmed; the eighth is not populated merely for appearance. Clocks arrive at both owners on absolute multiples of four logical ticks. There is no logical-time ISA instruction, so these generic events drive local countdowns. Context and cues traverse actual one-tick VM relay paths. Output cannot reach the outcome sensory port.

The host supplies only physical stimulus identity, amplitude, delivery time and transport correlation. It never supplies an association index, selected parameter address, correctness label, phase marker, or code update. Context-to-slot selection executes inside each owner. CORRELATION remains forbidden to local bytecode. The Core installs generic programs and permissions, connects the graph, and freezes irreversibly before experience.

## Local rule and byte map

The developer-authored rule records the last observed outcome within a bounded cue eligibility window. It is a conventional finite-state rule, not a discovered learning algorithm. Both context slots start at zero for both owners, regardless of the environmental association. No scientific target table has been created or installed.

| Storage | Meaning | Lifetime |
|---|---|---|
| RAM[0] | Last valid context identity, 1 or 2 | Fast; gated by RAM[1] |
| RAM[1] | Context countdown, 0..4 clock pulses | Fast |
| RAM[2] | Cue eligibility countdown, 0..3 pulses | Fast |
| RAM[3] | Context latched when the eligible cue arrived | Fast |
| RAM[4], RAM[5] | A and B association bits in DATA only | Persistent local configuration |
| Code byte 2, byte 5 | A and B operands of initial executed CONST instructions in SC/SSC/S0 | Persistent executable parameters |
| Registers R0..R7 | Per-activation scratch | Cleared by existing VM |
| Other RAM | Unused by the owner rule | No extra allocation |

Allocated RAM remains 8 × 256 = 2,048 bytes. Each owner uses four fast bytes and two retained one-bit values represented as bytes. Code and DATA capacities match at two association parameters per owner. Full bounded storage still includes active/candidate/saved programs, event transport and audit; this semantic byte count is not a claim that process memory is only 2,048 bytes. No glial state is enabled.

A valid context sets its four-pulse trace. A cue with a live trace latches context, opens a three-pulse outcome window and emits one positive spike if the selected retained parameter is one. An actual source-2 outcome during eligibility writes one; expiry without an outcome writes zero. Neither a context alone nor an outcome alone opens cue eligibility. Unsupported context identities invalidate the context trace rather than aliasing an existing slot. A third context cannot be learned under this declared capacity.

SC/SSC select the byte to change through VM branches, execute BEGIN/PATCH/COMMIT, and terminate that activation. Permissions allow only bytes 2 and 5 in the issuing owner's program. The new operands execute on later events and survive fast-state reset. The audit supplies owner, issuing PC, event metadata, candidate edits, full code preimage/postimage and instruction/register traces. No POKE, TRIAL, recruitment or host-mediated adaptation is used.

S0 denies code and synapse changes. SC allows code only. SSC additionally requests a local output link open iff either association parameter is positive. DATA reads/writes RAM[4:6] using immutable code and has no active synaptic plasticity, matching SC. The two bits can coexist; a write to one leaves the other unchanged. SSC has no presumed advantage. The readout and sensory programs reuse 008-A code unchanged.

## Timing, readout and interventions

Engineering episodes occupy 40 ticks. Context arrives at offset 1, cue at offset 1+gap, optional actual outcome at cue+outcomeGap. Default gaps are 3 and 4; tests also exercise context gap 7/19, outcome gap 20 and reordered sensory events. Clock phase is absolute and retained across episodes. These are mechanics fixtures, not frozen C2 schedules.

The detached probe records `positive` only for exactly one output strictly after cue and strictly before the hypothetical outcome. It records `none`, `late`, or `invalid` separately. Equality with outcome time counts as late. It runs to the full episode boundary, which is material to the audit-budget failure. No diagnostic outcome is delivered. Probes clear fast state and preserve DATA bytes 4/5 only, or preserve code for SC/SSC. Diagnostics may update their own detached state on expiry; that state never reenters training.

Code/configuration reset, synapse reset, output/context/cue path cuts and owner removal operate only on clones. Training-state fingerprints detect leakage. Snapshot/restore covers pending context delivery. Historical 008-A tests provide additional negative permission, forbidden opcode, commit-limit, queue, audit-reservation and delivery-order validation for the unchanged substrate.

## Unchanged bounds and blocker

Inherited limits: eight neurons, 256 RAM bytes each, 4,096 active program bytes per neuron, candidate/saved buffers bounded by program capacity, 32 pending events, 128 events per scheduler call, 8,192 instructions per activation, 8,192 delivered events and 2,000,000 instructions per machine lifetime, 100,000 audit records, and 128 changed commits per owner. The inherited Experiment008BWork ledger additionally charges incremental work across training and all detached probes to 8,192 deliveries / 2,000,000 instructions / 100,000 audit records. Checkpoint counters are not charged twice.

The engineering feasibility workload crossed the whole-case audit cap at **100,451**, while deliveries were **5,169** and instructions **73,600**. This is a diagnostic-work resource failure, not an exhausted association slot or incorrect mutation. Limits were not raised and evidence was not dropped. C2 was not frozen or executed. A future revision could investigate shorter diagnostic observation windows, but no such revision is claimed validated here.
