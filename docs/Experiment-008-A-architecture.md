# Experiment 008-A — local VM plasticity contract v1

Engineering specification, fixed before final validation. Not a scientific preregistration.

## Provenance and existing capability audit

Base repository D:/02_DEV/GIT/Anam was on experiment/007g-active-local-credit at fde3ccf965dcab9d4c219dd49102f7021ad5038e with substantial tracked and untracked work. The actual working-tree source closure was copied and hashed before editing (Experiment-008-A-preimages.json). The new branch is experiment/008a-local-neural-plasticity. No reset, stash, clean or commit was used. HEAD alone is not the source identity. Source staging under work008a is isolated from historical snapshots.

Reviewed reports: 003A/003B (preauthored feedback/coefficient rules); 004 (transactional self-edit); 005 (bounded distributed template/threshold model); 007-B/C (communication and candidate mechanisms); 007-F-C1/C2 (glial mechanisms and negative scientific result); 007-G (active-credit synthesis and orchestration memory violation). None is relabeled as proof of learning advantage here.

| Capability | Existing API/ISA | Limitation | 008-A change |
|---|---|---|---|
| Private candidate | BEGIN/PATCH/STAGE/ABORT | General arbitrary candidate | Reuse; commit may differ only at allowed byte offsets, same length |
| Self replacement | COMMIT/RESTORE, Neuron.ReplaceProgram | Ends activation, preserves RAM; rejected commit also ends activation | Reuse; permission and 128 changed-commit lifetime cap |
| Direct immediate edit | PEEK/POKE | POKE edits active array during event | PEEK retained; POKE forbidden in local-v1 to enforce next-event boundary |
| Synapse | LINK | Existing owner outgoing radius; v2 nonzero strength does not scale payload | Explicit owner/target allowlist; open/close only in fixture |
| Registers/RAM | eight byte registers, private 256-byte RAM | Registers reset; arithmetic wraps absent checks | Saturating/bounded VM rule, no new ISA |
| Metadata | SOURCE, CORRELATION, KIND | No logical-time opcode | Fixed general clock every four logical ticks; CORRELATION forbidden to the local program |
| Delivery | v2 scheduler, exact byte payload, deadline and dedup | Latest correlation supersedes prior; v3 groups would destroy timing | Use serialized v2, unique increasing time-slot epochs; no grouped delivery |
| Checkpoint | CaptureCheckpoint/Restore | Full detached state, no open circuit trial | Copy local permissions and commit counters; lifetime work already copied |
| Core freeze | Core.Freeze | Existing irreversible gate | New configuration entry uses same gate |
| Resource limits | activation/queue/run/audit caps | Per-RunUntil budget can restart | Add 8192 delivered events / 2,000,000 instructions over machine lifetime |

No TRIAL/CTRIAL, network publication, RECRUIT, scorer or external model is available to the live local-v1 execution. Runtime and candidate checks reject these opcodes; no host computes a threshold, chooses a patch byte or decides an owner should adapt. Both owners execute the same assembled sequence rule. An unchanged runtime remains the substrate, not a host learner. Astrocytes are not instantiated.

## State, timing and reset map

Eight neurons, 256 bytes RAM each; maximum active code 4096 bytes each. Each neuron retains at most one candidate and one saved buffer, separately bounded by code capacity. Audit is evidence, never an input to the neurons.

Roles 0/1 relay their own cue; 2 relays observed outcome; 3/4 independently adapt; 5 only records payload and a saturating count; 6/7 remain reserved. Paths: 0→3, 1→4, 2→3, 2→4, 3→5, 4→5. These are developer-selected interfaces, not discovered topology. Initial output paths are open. Fixed relay and readout have no mutation permissions.

Sequence owners: RAM[0] eligibility 0..3, RAM[1] evidence 0..4, RAM[2] window position 0..3, RAM[3] cooldown 0/1. All other RAM is zero/unused. Cue sets eligibility=3. A later real source-2 outcome while eligibility>0 clears eligibility and increments evidence, saturating at 4. A clock decrements positive eligibility; expiration decrements positive evidence, saturating at 0. Outcome before cue has no effect. Prediction is sent only to readout and never fed into source 2.

Every fourth clock closes an integration window. If cooldown=1, clear cooldown and skip update. Otherwise set cooldown=1, compute threshold=4-evidence and LINK strength=255 iff evidence>1, else 0. Then BEGIN/PATCH byte 2/COMMIT. Cue emits payload 3 only if 3>threshold. Every opcode and all decisions execute inside the owner VM. Clock schedule is independent of outcome relation. The protected adaptation handler cannot edit itself. The selected byte is the operand of the always-executed initial CONST R6. Structural fixture separately changes opcode byte 5 from ADD to SUB after its second own input; this is a prepared mechanical transition, already possible in 004, not algorithm discovery.

Homeostasis A: RAM[0] saturating output count 0..255, RAM[2] four-clock window, RAM[3] alternating cooldown. Input 0 is the declared clock token; nonzero input emits when input>threshold. On an active boundary, output count>2 increases threshold to at most 5; zero count decreases it to at least 1; otherwise unchanged. Count resets at each boundary including cooldown windows. Initial threshold is 3 at byte 2. A-high receives payload 9 on nonclock ticks, A-low receives only clocks, then identical payload 3 on isolated cleared clones. Eight clock windows suffice to reach bounds; subsequent silent windows reverse high excitability adaptation. Two-owner A repeats this mechanism in the same graph.

Readout RAM[0]=last payload, RAM[1]=count saturating at 255. Relays have no persistent rule state. Structural fixture RAM[0]=last arithmetic output, RAM[1]=history count saturating at 2. Working-state reset clears all 256 bytes, candidate/saved buffers and v2 inboxes on a quiescent clone, including eligibility/window/cooldown, with unchanged logical time, scheduler sequence and lifetime budgets. Program and graph resets are independent. Cut-path/remove-owner interventions modify only detached clones. No mutable clone is reintroduced into the trained instance.

The data-reference variant stores threshold in RAM[4], initialization marker RAM[5], with fixed bytecode. Its explicit reset preserves only these declared configuration bytes; clears all experience and fast state. Equal behavior is expected and does not establish superiority or mathematical necessity of code representation.

## Exposure and controls

Each exposure lasts 256 ticks: eight cycles of 32. Cue 0 at cycle tick 1, cue 1 at 17, observed outcome at 5 (paired), 13 (unpaired), or 21 (reversed). Each cue/outcome has a one-tick relay delay. Clocks arrive directly at owners every absolute fourth tick. Inputs: cues=3, outcome=1, clock=0. Deadline=delivery+3; correlation=delivery tick. The latter is transport-only and unreadable by the program. Total input counts, duration, amplitudes and clocks match across all three schedules. Unpaired outcome arrives after first cue TTL expires and before second cue. Reversal continues paired training without a Core call or reset. No phase indicator/reward/code fragment is sent.

S0: neither code nor synapses; SS: synapses only; SC: code only; SSC: both. All use identical initial bytes, topology and RAM; denied COMMIT still follows its historical end-activation boundary after normal RAM work. Denied LINK does not fault. SSC need not be best. The initial open output route means resetting synapses alone can retain a trained program response; causal null results are retained, and a separate closure fixture demonstrates the synaptic channel's independent effect.

## Hardware and audit contract

32 pending events, 128 dequeues per RunUntil, 8192 instructions per activation, 8192 accepted deliveries and 2,000,000 instructions per lifetime exposure, 100,000 audit records. Repeated calls/checkpoints do not replenish totals. Generalized candidate byte capacity equals active code capacity, but local commit also requires unchanged length. Successful changed commits capped at 128 per owner; unchanged valid commit terminates activation without spending a changed-commit token. Candidate validation is syntactic and permission-based, never semantic repair. Earlier RAM writes and completed LINK operations survive rejected commits/faults. Invalid candidate is discarded; active program unchanged. Opcode mutations cannot bypass verifier branch-boundary validation.

Audit includes logical time, owner/target, PC, every executed opcode and preinstruction register bytes, activation input/source/correlation, pre/post local RAM, candidate old/new byte, full before/after code at commit and transport sequence/deadline/payload. Version lineage is reconstructed from successful changed commits. Immediate next-event execution proves the written byte's effect. Candidate/saved buffers, queues/envelopes/inboxes, counters and local permissions are checkpointed. Registers are transient within an atomic activation. Cancellation is honored between activations, not promised as an instruction-level rollback.

The writer uses new directories and CreateNew. Gzip and hashing are streaming. Resource monitoring is outside the worker, sampled at 25 ms, counts worker plus watchdog; fixture workers spawn no subprocesses and use CreateNoWindow. Limit 512 MiB working-set sum, 180 seconds; sampling is not an OS-enforced allocation cap. Compilation and isolated historical checks are separate resource categories. No GPU, Ollama, external model or system-setting change.

Audit reservation detail: local-v1 reserves 2 × activation instruction limit + maximum pending events + 8 records before dequeue. Instruction/mutation records need at most two per instruction; SEND adds at most the bounded queue capacity before it must stop. This conservative check prevents audit exhaustion from hiding partially executed work or consuming a commit token without evidence. Historical default reservation is unchanged.
