# Experiment 008-B — registered protocol v1

Frozen before any seed 800100–800139 VM execution. User authorization: “Pokracuj s 008-B”. This supersedes the earlier proposal's NOT RUN state prospectively; the original proposal and every 008-A artifact remain unchanged. Engineering preflight used seed 17 only, and was excluded from scientific analysis. Its pass criterion was execution/oracle/budget correctness, not learning performance. The 008-A neuron programs, Engine and hardware limits are byte-for-byte unchanged. No post-outcome learning-rule tuning is permitted.

## Question and units

Does the fixed local association rule improve cue-only classification on new histories versus removing its plasticity? Forty independent predetermined pseudorandom histories, seeds 800100–800139, are the resampling units. The 960 cases are matched conditions, not 960 independent samples. Repeat each complete seed in a fresh OS process; 1,920 case executions do not increase scientific n beyond 40.

Conditions: S0, SS, SC, SSC, DATA and secondary SSC_RENAMED. The first four use the exact 008-A permission table. DATA uses fixed code, RAM[4] threshold and RAM[5] initialization marker with synaptic permission enabled, matching SSC's functional rule. SSC_RENAMED uses role-to-ID mapping [7,6,5,4,3,2,1,0]; all interfaces are relabeled together. This is representational equivariance after matched exposure, not zero-shot semantic generalization. An independent conventional bounded state-machine reference, containing two channels in one object, receives the same delivered local inputs and is never fed back into the VM. Equality is allowed and expected; multiple neurons are not asserted computationally necessary.

## Exposures, matching and exact timing

Four exposure types: paired, temporally shuffled, neutral cue-only and rest clock-only. Each case has acquisition, 32 ticks of clock-only retention, and reversal without resetting learned properties. Each acquisition/reversal block has **24 total cue opportunities: 12 per cue**, each occupying 40 logical ticks. This resolves the proposal's ambiguous opportunity count before outcomes. Each block lasts 960 ticks. Two blocks plus retention last 1,952 ticks. All clocks arrive at absolute multiples of four; two clock deliveries per pulse, one to each owner. They continue without a phase reset. Diagnostic clones do not advance the live machine.

Acquisition-predictive cue = seed modulo 2; reversal-predictive cue is the other channel. Slot order is Fisher-Yates shuffled with xorshift32, initialized by uint(seed) XOR uint(block+1)*0x9E3779B9. Within each cue, all twelve combinations of cue offset 1/2/3/4 and training gap 2/6/10 occur exactly once. The VM receives no seed, phase, condition, expected output or episode label. Transport correlation equals event tick but CORRELATION is forbidden to the local VM.

Paired: every predictive cue is followed by an external outcome at cue offset + gap. Nonpredictive cues have no outcome. Shuffled: the twelve outcomes are assigned to a random selection/permutation of twelve slots; their offsets are 25–28, chosen to preserve each original outcome's clock phase. Cue order/timing, all counts, amplitudes, total duration and clock events are identical to paired. Validation proves every shuffled outcome arrives after eligibility expiry and before the next cue. This is a constrained temporal shuffle, not a claim to preserve every inter-event interval distribution. Neutral has identical cues/clocks/duration but no outcomes. Rest has clocks/duration only. Their event-count differences are explicit controls, not silently described as count-matched.

Per block paired/shuffled deliver 24 external cues + 12 external outcomes + 480 direct owner clocks. Neutral omits 12 outcomes; rest omits both cues and outcomes. Amplitudes: cue 3, outcome 1, clock 0; v2 exact-byte transport and relay delays unchanged. Cue reaches its owner one tick later; a prediction reaches readout after another tick. Late training gaps may cross expiry for some phases; these observations remain included, without changing eligibility to improve performance.

Exact schedules are recorded in Experiment-008-B-registered-schedules.json and hashed before execution. Schedule generation is the only randomization; execution and analysis are deterministic given frozen inputs.

## Read-only assessment and causal interventions

Assess acquisition, post-retention and reversal. Each main assessment uses 32 independent clones: two cues × four phases × gaps 3/7/11/15. Probe cue is scheduled at live tick + 4 + phase; no actual outcome is delivered. Count successful readout activations strictly before cue tick + hypothetical gap. Add one silence probe per stage. Main primary endpoint is post-retention performance. All replicas start from the same respective checkpoint, never from another diagnostic's state.

This evaluates **immediate classification of a cue before a hypothetical outcome**. It is not a test of learning an outcome's delay: the rule emits on cue, and identical behavior across these test gaps must not be advertised as learned interval prediction. All late/missing/false responses remain in denominators.

At acquisition/reversal, probe both cues separately after: clearing fast state and local experience; resetting programs only; resetting synapses only; resetting both; cutting the currently relevant readout path; removing the corresponding owner; resetting DATA configuration. These seven interventions use phase 1, gap 7. For code-based conditions DATA-reset is an explicit no-op. For DATA, program reset is an explicit no-op. Fast reset clears all RAM except DATA configuration bytes 4/5, and clears candidate/saved buffers and inbox metadata. DATA configuration reset clears only bytes 4/5; its initialization handler returns the initial threshold on the next activation. All probes uniformly discard obsolete inbox/candidate state at a quiescent boundary while preserving RAM, unless the intervention says otherwise. Unique future correlations make that normalization behaviorally inert. Program/synapse changes affect detached clones only; before/after fingerprints guard the trained instance.

After each of the 24 opportunities in each block, evaluate both cues on short clones (phase 1, gap 7). Stable change is confirmed only after three consecutive opportunities with positive cue predicted and negative cue silent; record the third opportunity, not a backdated first observation. No confirmation within 24 is right-censored and encoded 25 in compact tables, with censor counts reported separately. This is descriptive, not an additional tuning signal.

After reversal, repeat the 32-cell assessment with cue channels swapped at the input while semantic labels stay fixed. This deliberate coding shift does not remap the learner to the correct answer and may expose failure of transfer. It is secondary, not silently pooled into the main success endpoint.

## Metrics, analysis and success gate

Per history/condition: early true predictions, false alarms, misses, balanced accuracy, latency, silence false alarms, phase/gap responses, experiences to stable change, changed commits, synapse requests, deliveries, VM instructions and audit work. All training, relays, clocks and diagnostic-clone incremental work are charged. Inherited checkpoint counters are not charged twice. Reference transition counts have different units and are not equated with VM instructions.

Primary paired contrast: post-retention SSC balanced accuracy minus paired S0, matched by seed. Success requires all of:

1. Mean difference at least 0.15, and lower bound of two-sided 95% whole-history bootstrap CI strictly above zero.
2. SSC false-alarm rate to nonpredictive cues at most 0.10, and zero observed silence false alarms.
3. Mean reversal balanced accuracy at least 0.70 at the assessment after 24 reversal opportunities.
4. Paired SSC exceeds temporally shuffled SSC, with mean difference > 0 and lower 95% paired bootstrap bound > 0.
5. All 40 histories × 24 cases complete, independent-process replay is exact, oracle checks and resources pass.

Criteria 1, 3 and the 0.10 threshold are retained from the proposal. The conjunctive shuffled confidence and silence requirements are fixed now before results. Report null and negative outcomes without changing thresholds. No excluded seeds, replacement histories, early success stopping or post-hoc extension. A resource/implementation failure stops the matrix, retains partial evidence and prevents a confirmatory PASS.

Bootstrap: 10,000 samples of 40 whole matched histories, with replacement, xorshift32 analysis seed 800199; percentile indexes floor(p*(N−1)). Compute primary, shuffled, reversal intervals in that order, then secondary matrix/ablation intervals in the fixed script order. Secondary contrasts and intervals are exploratory, not extra uncorrected success tests. Report all matrix cells, including no-change conditions. Uncertainty concerns this declared schedule generator, not biological populations or arbitrary sequence tasks.

## Resource, provenance and replay protocol

Eight neurons; 256-byte RAM; ≤4,096 bytes active code; existing bounded candidate/saved buffers. Fixed 008-A runtime caps: 32 pending events, 128 events/scheduler call, 8,192 instructions/activation, 8,192 deliveries and 2,000,000 VM instructions per machine, 100,000 audit records. The 008-B ledger additionally sums fresh training and all diagnostic-clone work within each case against the same exposure totals. No budget restart between acquisition, retention and reversal. The conservative audit reservation from the final 008-A release remains unchanged.

One external PowerShell watchdog and one .NET worker at a time; worker executes all 24 matched cases for one seed sequentially, spawning no children. Sum sampled working sets ≤512 MiB, 25 ms requested sampling period, 180 s per process. Internal cancellation at 170 s and checks at each logical tick; outer watchdog terminates on violation. CLR: workstation GC, 0x10000000 heap limit. Monitoring failure is RESOURCE_MONITORING_BLOCKED. Sampling is not an OS-enforced allocation cap. Build trees are reported separately with a 2 GiB operational guard; no compilation peak is hidden in a worker-only figure.

Streaming gzip JSONL contains initial/final states, every instruction/register, activation RAM, mutation and transport event; diagnostic traces store incremental audit with explicit before/after intervention snapshots. Hash/compress with bounded buffers. Analysis reads one seed summary at a time and never materializes all audit streams. Keep CPU/memory measurements outside deterministic replay hashes. Preserve development attempts, original 008-A files and preimages. No GPU, Ollama, external model, Rust migration, glial extension or system setting change.
