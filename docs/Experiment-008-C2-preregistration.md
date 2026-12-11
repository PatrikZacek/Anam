# ANAM 008-C2-v1 prospective preregistration

This specification is final for version 008C2-v1 and must be committed and frozen before the first confirmatory execution. Engineering evidence uses a separate domain. Scientific execution is authorized by the user's pasted assignment of 2026-11-07, conditional on all preparation gates. Historical C1_FAIL and C1B-D200K engineering PASS remain unchanged. This study cannot change the learner, ISA, RAM, topology or learning rule.

## Models and information boundary

Six conditions: S0, SC, SSC, DATA, SHUFFLED (SC with decorrelated outcomes), independent FSM. Forty new matched histories per condition: 240 primary cases and 240 independent-process replays. History, not case, clone or replay, is the experimental unit. Initial neuron programs/network remain the exact C1/C1B implementation. The environment chooses outcomes; neither model receives the seed, phase, expected answer, target table, reversal flag or association address. Program/configuration changes originate from local observations. FSM transitions are separately implemented over the same observable event stream and generic transport rules; it does not invoke bytecode or read VM outputs.

## Seeds, family definitions and exact opportunities

Index 0..39, decimal with no zero padding. Domain UTF-8 `ANAM-008C2-v1/confirmatory/<index>`; SHA-256; seed is first four bytes as unsigned little-endian uint32. Full digests, extracted seeds and exact paired/shuffled main schedules are saved in seeds.json before execution. Duplicate seeds block freeze rather than receiving replacement histories. Engineering uses `ANAM-008C2-v1/engineering/0..3` only. No confirmatory learner execution is permitted for tuning.

Families are indexes 0–9, 10–19, 20–29, 30–39. Every family retains A before B, to identify interference. **The initial blocked/interleaved distinction refers to cue order within each context, not interleaving A and B before the A baseline.** This explicitly resolves the earlier ambiguous draft. A/B context ordering is not claimed experimentally varied.

Each of A/B/C/E/F has eight 40-tick opportunities. A uses context 1; B/E/F context 2. D, inserted after C, has 32 clock-only ticks. The live instance runs continuously: A ends tick 320, B 640, C 960, D 992, E 1312, F 1632. No reset or phase marker reaches the learner. Each A/B/E/F block contains four observations per cue. C has two observations per context/cue cell.

For within-block index i=0..7, let q=seed AND 1 and p=seed unsigned-shift-right 31:

| Family | A/B/E/F cue before XOR q | C context | C cue before XOR q | Context phase | Context-cue gap | Extra activity |
|---|---|---|---|---|---|---|
| 0 blocked cues | floor(i/4) | 1+floor(i/4) | i mod 2 | 0 | 3 | none |
| 1 interleaved cues | i mod 2 | 1+(i mod 2) | floor(i/2) mod 2 | 0 | 3 | none |
| 2 variable timing | i mod 2 | 1+(i mod 2) | floor(i/2) mod 2 | (seed >>> (2i)) AND 3 | [3,7,11][(seed >>> (2i)) mod 3] | none |
| 3 unrelated activity | i mod 2 | 1+(i mod 2) | floor(i/2) mod 2 | (seed >>> (2i)) AND 3 | 3 | byte 9 to disconnected neuron 7 at slot+2 |

Context input is slot+1+phase, byte 1 or 2 at port 6. Cue is contextTick+gap, byte 3 at port cue. Actual positive outcome is byte 1 at port 2, cueTick+4. Negative outcome is absence, not a correctness event. Clock events to owners 3/4 occur at every absolute multiple of four; they are independent of targets. Transport uses the unchanged exact-byte v2 relay, deadlines and deduplication.

Private environmental target: in A, cue p is positive; in B before E and after recovery F, cue p XOR 1 is positive. At E only B changes, so its positive cue is p while A remains p. The rule is stored only in the schedule/evaluator layer. All model constructors remain target-independent. Each context includes both positive and negative observations.

SHUFFLED uses exactly the same cue/context events and outcome count/amplitude per slot but moves each actual outcome to slot+32+phase, after eligibility expiry and before the next slot. This preserves the original outcome clock phase because permitted gaps are 3 mod 4, but does not preserve every inter-event interval or context-outcome gap distribution. No stronger matching claim is made.

## Complete measurement and diagnostic branches

Use C1B's 288-probe protocol and D200K ledger. Trajectories: four-cell grid after opportunities 2,4,6 of A/B/C/E/F = 60 probes. Four-cell endpoints after A/B/C/D/E/F = 24 probes. Endpoint at opportunity 8 also serves as that trajectory point, avoiding a duplicate. Full trajectories are reported at two-opportunity resolution. There is no backdated exact convergence estimate. Endpoint convergence and intermediate observations are descriptive, with failure to meet the relation by opportunity 8 reported as right-censored.

Every probe starts from a detached quiescent clone. Clear fast state and stale inbox/buffers, preserve executable parameters for SC/SSC, RAM parameters for DATA/FSM. Default context offset 1, gap 3, reveal lag 4. End tick is max(4*(floor((contextTick+1)/4)+4), 4*(floor((cueTick+1)/4)+3), cueTick+3): both traces expire and possible output drains. The verified timing contract is specific to the unchanged program. Short/full windows were tested at phases 0..3, gaps 3/7/11/19, including late-boundary classification; no new timing outside this domain is used.

After B and E, perform each intervention on all four cells: program reset; persistent configuration reset; synapse reset; output/context/cue path cut; single owner removal; snapshot restore; missing context; missing cue = 80 probes. Inapplicable program/config resets remain explicit null interventions. Program reset for DATA/FSM is null; configuration reset for code-only representations is null. S0 supplies frozen-learning control. FSM path interventions act on its corresponding input/output transport channels, not on invented neural ownership.

After D and E: phase 0..3 × context-cue gaps 3/7/11 × four cells with irrelevant port-7 activity = 96 probes. This is within-family timing/workload robustness, not learning arbitrary relations or filtering meaningful distractors. After F: physical cue swap without retraining; cue-before-context reordered delivery; semantic identifier rename preserving physical interfaces = 12 probes. The rename is an identical-interface control, not a test of physical neuron renumbering or physical-channel transfer.

Four detached diagnostic training branches receive eight opportunities and four final probes each: retained F recovery starting from the saved E checkpoint; fresh F recovery; physical-channel-swap relearning starting from F; removed-outcome learning from fresh state. Total 32 additional diagnostic opportunities and 16 probes. All count toward the same complete-case ledger, without giving extra opportunities to the main live instance. The retained recovery anchor is clarified from C1B's resource fixture to post-E, so it measures actual recovery rather than extra rehearsal after F. Timing and target relation are matched to fresh F recovery; absolute timestamps differ by a multiple of four. Only final branch scores are compared; no faster-reacquisition claim is supported without a full matched acquisition trajectory.

Before/after state fingerprints check every probe source; they cover protocol state, counters, permissions, code/RAM, and append-only audit length/last record. Deep-copy behavior is independently covered by snapshot/clone fixtures. Diagnostic results are never read by the training schedule. No scientific computation calls Core after initialization. Every input, local mutation, instruction/register audit, response and intervention snapshot is streamed in complete operation records.

## Readout and scoring

Exactly one output strictly after cue and strictly before reveal = positive. No output = none. Exactly one output at/after reveal = late. Multiple outputs, output at/before cue, or output without cue = invalid. Only positive on a positive target or none on a negative target counts as correct. Late and invalid are errors for either target; they are not rewarded as correct negatives. Sensitivity and specificity include those errors. False alarms separately count valid positive responses on negative targets; missed events include all nonpositive responses on positive targets. Report late/invalid rates and output latency separately.

BA is 0.5*(sensitivity+specificity), across the four cells or the two cells of a context. Endpoint tests always include both target classes. Primary functional subject is SC; S0/SHUFFLED are paired causal controls. SSC, DATA and FSM comparisons are descriptive representation analyses, not additional uncorrected primary success tests.

## Prespecified inference and joint success

Four registered one-sided exact paired sign tests (BigInt binomial coefficients, ties excluded) on the following history-level variables. Their nulls concern paired medians; mean-effect uncertainty is separately estimated by bootstrap:

1. post-C BA(SC) − BA(S0): H0 median <=0.
2. post-C BA(SC) − BA(SHUFFLED): H0 median <=0.
3. A-after-B BA(SC) − A-before-B BA(SC) + 0.05: H0 median retention loss >=0.05.
4. min(A-original post-E BA, B-reversed post-E BA) −0.75 for SC: H0 median joint reversal score <=0.75.

Holm correction across these four tests, familywise alpha .05. Exact sign inference is conditional on these independently SHA-derived history schedules; it is not a biological-population inference. Report all per-history paired values, not only p-values.

10,000 whole-history bootstrap draws, stratified by family (ten replacement draws within each family per replicate), retaining every matched condition and stage. Xorshift32 analysis seed 800301; each draw is floor(U*10). Use identical resampled histories for all four contrasts, percentile indexes floor(.025*(9999)) and floor(.975*(9999)). Report two-sided 95% intervals. Do not resample clones/cases separately. Degenerate intervals are explicitly limited to the generator.

Joint functional success requires every technical case/replay/resource gate, every Holm-adjusted primary p<=.05, and all of:

- Mean contrasts 1 and 2 >=0.15 BA with lower 95% bounds >0. The margin demands a practical departure from the silent 0.5 baseline, not mere passage of code.
- Mean A-before-B, A-after-B and B-after-B BA each >=0.75; retention contrast lower bound >−0.05. This rules out retaining an unlearned silent baseline and requires concurrent performance.
- Lower 95% bound of mean joint reversal minimum >0.75; mean A-post-E minus A-post-B >=−0.05. Taking the minimum ensures one correct context cannot compensate for destroying the other. On a two-cell context score, >0.75 is deliberately a demanding joint-discrimination criterion.

These margins are chosen from the task semantics and balanced-chance baseline, before confirmatory results. They are not tuned against development accuracies. Post-D retention, full intermediate trajectories, causal interventions, latencies, state occupancy, actual execution of changed constants, synaptic/RAM changes, costs and family summaries remain reported secondary outcomes. Equivalent DATA/FSM performance does not negate associative learning; it does negate any demonstrated necessity/superiority claim. CPU, VM instructions and FSM transitions are different units, not interchangeable efficiency proofs.

## Resources and independent FSM capacity

VM conditions use only 008C1B-D200K: 200,000 aggregate audit+evidence, 100,000 audit per VM, 8,192 cumulative accepted deliveries, 2,000,000 VM instructions per whole case including every clone. All old neuron/program/queue/activation/commit bounds remain active. No reset or process boundary restarts the case ledger. Initial root audit and final evidence frames are included; inherited checkpoint audit is not recharged.

FSM has two six-byte owner records: context, context TTL, eligibility TTL, latched context, A/B association bits represented as bytes. It is one conventional bounded component with four retained bits and eight fast bytes. Generic transport holds eight inbox epochs/deadlines/source masks and a 32-event priority queue with deterministic sequence order. Explicit modeled storage: 12 state +64 link mask +2 removed-channel flags +96 inbox metadata +32*29 queue bytes +32 clock/counter bytes =1,134 logical bytes; CLR object overhead is separately measured in process working set. The queue shape is fixed; no unbounded association dictionary or VM program exists. Code storage, allocator overhead and instruction work differ from VM representations and are not silently equated.

FSM keeps the same context four-pulse / eligibility three-pulse observation rule and single-bit updates, independently implemented. It models one-tick relays, one-tick output delivery, deadlines and latest-epoch at-most-once receiver behavior. Its event API accepts only (tick,port,value), not stage/target. It is compared to SC's absence of active synaptic adaptation. It has no executable mutation budget: the association capacity is matched, not every representation-specific edit permission. FSM work caps: 8,192 attempted deliveries, 8,192 accepted transitions, 200,000 transition/evidence records per complete case; 32 pending events and 128 events per logical tick. Snapshot/restore is supported at the quiescent boundaries used here. FSM transitions are not VM instructions. Scientific equality with Anam is neither required nor assumed.

Runtime is CPU-only, <=512 MiB sampled process-sum including worker plus invoking PowerShell orchestrator/watchdog. No worker launches helper processes. Each primary case and each replay is a separate fresh process with the unchanged 180-second invocation deadline. Compilation includes child compiler processes and is separately measured under 2 GiB. New C2 monitor records process CPU milliseconds where available, distinguishing sampled subprocess totals and final worker CPU; unavailable fields must remain null. Analysis/export/hash processes are separately monitored under 512 MiB. Sampling is not an OS hard allocation cap.

## Freeze, execution and failure handling

Before freeze: verify every historical artifact/preimage; run FSM/reset/timing/snapshot fixtures, complete four-development-history × six-condition preflight and independent replay; verify analysis, export, hash reconstruction, statistics and watchdog guards. Structural validation of all registered schedules must not execute a confirmatory learner. Store exact dependency bytes in source and binary bundles, including uncommitted C1/C1B dependencies, and hash all source/specification/binary inputs.

Commit only the explicitly new 008-C2 experiment source, scripts, protocol, engineering evidence and bundles. Existing uncommitted work must not be staged. The runner verifies every frozen input before and after execution and verifies that the prospective freeze commit is an ancestor. No rules, histories, budgets, scoring or criteria may change after the first case. A technical failure stops the matrix and retains partial artifacts; it is not silently replaced. A corrected scientific implementation requires a new version and prospective freeze. No other experiment is launched.
