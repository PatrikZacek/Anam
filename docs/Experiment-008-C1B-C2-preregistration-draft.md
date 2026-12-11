# Experiment 008-C2 — updated prospective design draft after C1B

**DRAFT — NOT FROZEN — NOT AUTHORIZED TO EXECUTE.** This document proposes the measurement protocol made feasible by C1B. It is not a preregistration of already observed scientific results. No confirmatory history was generated or executed by C1B. Historical C1_FAIL remains unchanged; the C1B pass applies only to its opt-in diagnostic profile and declared development workload.

## Research question and representations

Test whether the unchanged, developer-authored VM-local rule acquires crossed context/cue associations, retains A after B, selects current context and reverses B without destroying A. Separate mechanistic evidence from computational advantage. Do not infer autonomous rule discovery, meta-learning or topology discovery.

Four primary conditions S0/SC/SSC/DATA × forty histories = 160 cases. Additional forty SC-SHUFFLED and forty conventional FSM cases = 240 registered cases. Every complete case receives a fresh-VM execution and independent-process replay, which do not increase scientific n. Primary resampling unit is the history, preserving all matched conditions and family membership.

The environment/evaluator alone defines outcomes: let p be a seed-derived cue identity; A predicts outcome for p and not the other cue, B for the opposite cue. At E only B reverses; at F B returns to its original relation. No target table, phase marker, correctness bit or parameter address enters the neurons. Absence is still the expiration of the actual bounded observation window. S0 uses identical sensory paths with learning disabled. DATA has the same two one-bit parameters per owner and information access as SC. Synaptic advantage is not assumed.

## Proposed exposure budget

A: eight A opportunities balanced across cues; detached measurement. B: eight B opportunities balanced across cues on the same retained instance; measure both contexts. C: eight balanced interleaved opportunities across all four combinations. D: 32 ticks of unrewarded retention. E: eight B-only reversed opportunities; assess A and B. F: eight B-only recovery opportunities. Main live total **40 opportunities**, all **40 ticks** long. Clocks remain absolute multiples of four and no phase reset is supplied to the learner. Context/cue gaps 3,7,11 and context offsets 1..4 fit the tested timing domain; the proposed actual outcome lag is four ticks.

Four schedule families, ten histories each, must be precisely resolved before freeze: blocked initial exposure; interleaved initial exposure; variable context-cue gaps; matched distractor sequences. **Open design issue:** an initial cross-context interleaving family cannot silently replace the mandated A-before-B retention measurement. The final design must define how its interleaved exposures coexist with that measurement under the unchanged opportunity budget, or explicitly amend the family definition before authorization/freeze. C1B histories stress cue order, timing and distractors but do not resolve this scientific-design issue.

Proposed confirmatory domain: UTF-8 `ANAM-008C-v1/confirmatory/<index>`, indexes 0..39 without zero padding; seed = unsigned little-endian uint32 of the first four SHA-256 digest bytes. Publish all full digests and extracted values, detect collisions before execution without silently replacing a history. Use an explicitly frozen deterministic generator and exact schedules. Do not generate or execute these histories as part of C1B.

## Updated measurement schedule

Trajectory grids: all four combinations after opportunities 2,4,6 and 8 in each A/B/C/E/F block. Opportunity 8 reuses that block's endpoint rather than executing a duplicate grid. A/B/C/D/E/F endpoints total 24 probes; distinct intermediate trajectory probes total 60. Resolution is **two opportunities**. Report convergence as an interval between measured checkpoints or right-censored, never an exact unobserved opportunity. Any stability criterion must operate on these fixed observed checkpoints and be frozen before execution.

Each probe is a fresh, detached quiescent clone with fast-state reset preserving SC/SSC code or DATA bytes 4/5. For context at tC and cue at tQ, finish at max(4*(floor((tC+1)/4)+4), 4*(floor((tQ+1)/4)+3), tQ+3). This preserves both trace expirations, relay output, strict pre-outcome prediction and late-response classification. Default observation is 16 ticks, versus historical 40. A code/timing change invalidates the existing equivalence proof and requires a new engineering check.

Readout categories: one output strictly after cue and before hypothetical outcome = valid positive; no output = none; output at or after outcome = late; multiple, pre-cue or cue-less output = invalid. Late/invalid responses do not count as correct positive predictions and must be reported separately, not silently merged into successful negatives. Score every registered combination including failures. The final scoring treatment of ambiguous negative trials must be explicit before freeze.

After B/E: code reset, persistent DATA reset, synapse reset, output/context/cue path cut, single-owner removal, snapshot/restore, missing context, missing cue, each on all four combinations = 80 probes. Representation-inapplicable resets remain declared null interventions. S0 supplies frozen-plasticity control. Capacity and permission violations remain engineering fixtures, not scientific samples.

After D/E: phase 0..3 × gap 3/7/11 × all four combinations with fixed irrelevant activity = 96 probes. C1B's distractors go to the disconnected reserved neuron 7; robustness here must be described as transport/workload robustness, not learned rejection of informative distractors. After F: physical cue-channel swap without retraining, reordered cue/context delivery and identifier rename preserving physical interfaces = 12 probes. Identifier rename is an identical-interface control and must not be advertised as transfer to swapped physical channels or a tested physical-neuron permutation.

Detached F diagnostics: eight opportunities of retained recovery, eight matched fresh recovery, eight physical-swap relearning, eight removed-outcome observations, with four final probes per branch = 32 diagnostic opportunities and 16 probes. Together: **288 probes**, **40 live opportunities**, **32 detached control opportunities**. These extra control exposures never extend the live learner's training. Their full work is charged to the same case. Compare retained/fresh recovery before discussing acceleration; faster reacquisition alone is not meta-learning.

SHUFFLED must freeze its event-generation algorithm and matching claims. C1B uses outcomes shifted to slot offset 32+phase, outside eligibility, preserving counts/amplitudes/clock phase but not all inter-event intervals. Do not describe that as exact preservation of every timing distribution. If C2 requires a different decorrelation scheme, rerun the complete engineering preflight before freeze.

## Outcomes and inference proposal

P1: post-C contextual balanced accuracy across four combinations, sensitivity, specificity, false alarms, misses, invalid/late rates and latency. P2: A-after-B minus A-before-B plus simultaneous A/B performance; a silent 50% baseline cannot qualify as retention. P3: post-E correctness of changed B and unchanged A, with all fixed trajectory checkpoints. P4: paired SC−S0 and SC−SHUFFLED post-C effects.

Proposed registered primary contrasts: (1) SC−S0 post-C BA, (2) SC−SHUFFLED post-C BA, (3) paired A retention after B versus before B, (4) selective-reversal joint score averaging A-original and B-reversed. The final retention margin, minimum acquisition floor and directional null for contrast 4 must be specified before freeze; none is inferred from C1B outcomes. A possible prespecified retention margin is −0.05 BA, but this remains a proposal, not a silently accepted success condition.

Report every paired history effect. Use whole-history bootstrap, stratified within each ten-history family, 10,000 resamples, fixed analysis seed 800301. Keep conditions and all stages together in each draw. Report percentile 95% intervals. Use exact paired sign tests on nonzero differences where applicable, and Holm correction across the four registered primary tests. A noninferiority interpretation requires its corresponding margin/null, not merely a nonsignificant difference. Degenerate endpoint intervals describe only the fixed schedule generator and do not imply broad certainty.

Secondary comparisons: SC−DATA, SSC−SC, VM variants versus independently implemented FSM; learning occupancy, actual subsequent execution of modified code, mutation owner/PC/preimage, synapse changes, RAM changes, communication, work and memory. VM instructions and FSM transitions have different units. A larger implementation instruction count is not proof of a fundamental computational disadvantage. Report exact comparator equality if found and do not claim multi-neuron necessity from path ablation alone.

## Resources, replay and conditions before freeze

Opt-in **008C1B-D200K** for every compared VM condition: cumulative training plus diagnostic ledger <=200,000 VM-audit/evidence records, <=8,192 delivered events, <=2,000,000 VM instructions. Individual VM audit remains 100,000; eight neurons, RAM, program length, queues, instruction/activation limits and commit caps remain unchanged. Record live, trajectory, endpoint, causal and robustness costs separately and together. No process split, clone or checkpoint resets the cumulative case totals. Stream full evidence; do not drop mutation, local provenance or response records.

One history per sequential worker, independently replayed in a fresh process. PowerShell orchestrator and watchdog are one process; include it, worker and any actual helpers in the <=512 MiB runtime working-set sum. Compilation is separately monitored under 2 GiB. Preserve resource sampling limitations. CPU seconds require new explicit measurement before a future scientific run; the inherited watchdog's wall time must not be relabeled CPU time.

Before any C2 authorization/freeze: resolve schedule-family and scoring/null details; implement and preflight the standalone FSM under matched information/capacity with separately explicit work/evidence accounting; finalize the target/decorrelation generators; generate/hash exact schedules and seeds; freeze all learning/source/binary/dependency files and statistical scripts; publish a source bundle and prospective commit containing only authorized new files. Freeze must precede all confirmatory observations. Engineering PASS does not waive these prerequisites.

No seeds/opportunities/acceptance rules may be added after a failure. A scientific defect requires preserved failed evidence and a separately versioned prospective freeze. This draft creates no automation and authorizes no execution.
