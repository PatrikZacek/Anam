# 008-C1B diagnostic engineering plan — before validation

Engineering only. C2 is not authorized. The historical C1_FAIL and its source remain untouched. No neuron, VM, topology, memory map or learning rule changes are permitted. New diagnostic classes call the existing network factory and environmental input APIs.

Initial profile: unchanged 100,000 case-wide audit/evidence records, 8,192 deliveries and 2,000,000 VM instructions. Each VM additionally retains all historical limits, including its own 100,000-record audit buffer and 128 changed commits per owner. Every fresh root's initialization audit and every incremental clone operation are charged. No subprocess or clone resets the case ledger. Categories: live, trajectory, endpoint, causal, robustness. Counts are deliveries, instructions, VM audit records, extra evidence records. Audit total is the sum of the last two.

## Observation change

For context input at tC and cue input at tQ, end = max(4*(floor((tC+1)/4)+4), 4*(floor((tQ+1)/4)+3), tQ+3). Context and cue relay latency is one tick. Clock inputs queued before relay deliveries at an equal tick mean the first relevant countdown pulse is strictly later than that delivery. Four context pulses and three cue pulses suffice for both expirations. The only SEND branch is cue-triggered, so no prediction can appear after draining cue+2; tQ+3 is conservative. Default end is tick 16, versus the historical 40. Nonstandard timing and absent inputs use the same conservative end calculation. There is no late-response cutoff based on the hypothetical reveal time: late output is retained and classified.

Validate short versus full 40+phase windows on all four representations, phases 0..3, context gaps 3/7/11/19 and reveal gaps 2/4. Compare exact output times, response classification, all RAM/programs, synapses and absence of relevant trailing output/mutation. Test empty, valid, equal-to-reveal late, later-than-reveal late, multiple outputs and pre-cue/absent-cue invalid cases. No shortened training episodes.

## Full workload fixed before measured case execution

Four development histories numbered 0..3, disjoint from any SHA-256 confirmatory domain. They stress normal order, reversed cue order, variable gaps/clock phases, and high outcome activity with irrelevant neuron-7 events. They do not use the crossed scientific target family. Each history runs S0, SC, SSC, DATA and SHUFFLED (SC with outcome at slot offset 32+phase, beyond eligibility). This is 20 engineering cases, not independent scientific samples. Results do not tune learning or schedules.

Each main instance retains state across A/B/C/D/E/F. A and B each get eight opportunities in their context, C gets eight balanced interleaved opportunities, D rests 32 ticks, E selectively changes only B for eight opportunities, F restores its prior developmental relation for eight. Total main training remains 40 opportunities of 40 ticks. History 3 stresses uniformly positive outcomes; this deliberate resource stress is not a selective-reversal performance test.

Four-combination trajectory grids occur after opportunities 2,4,6 in each training block: 60 probes. Four-combination endpoint grids after A/B/C/D/E/F: 24 probes. The block endpoint also serves as its opportunity-8 trajectory point; no duplicate measurement of that checkpoint. Resolution is now two opportunities, rather than one. Convergence intervals must be reported at this resolution, not backdated to an unobserved opportunity.

After B and E: program reset, persistent configuration reset, synapse reset, output/context/cue path cuts, single-owner removal, snapshot restore, missing context, missing cue; all four combinations = 80 probes. Main S0 supplies frozen-plasticity control. Every intervention runs on a detached clone, with before/after live-state fingerprint assertions. Program/config resets are explicit null interventions where representation-appropriate.

After D and E: 4 phases × 3 gaps (3,7,11) × 4 combinations, each with irrelevant neuron-7 activity = 96 probes. After F: physical cue swap without retraining, cue-before-context reordering, semantic identifier renaming with physical interfaces preserved = 12 probes. Identifier rename is explicitly an identical-interface observation, not a physical-neuron renumbering test.

After F, detached branches add: retained versus fresh recovery (eight opportunities each, four probes each); relearning after physical channel swap (eight opportunities, four swapped probes); removed outcome observation (eight opportunities, four probes). These 32 additional diagnostic training opportunities are charged to causal/robustness, never added to the main learner's 40. They are fixed diagnostic control exposures, not additional opportunities selected after performance failures. Total probes: 288; live 40 + detached diagnostic 32 exposure episodes.

Endpoints, null interventions and all negative/late results remain in evidence. Capacity rejection and code permissions are inherited mechanics regressions. The conventional FSM comparison belongs to the future C2 design; C1B validates the resource workload for the five VM conditions, not a new FSM implementation or scientific equivalence claim. A future FSM implementation must have an explicit independent cost ledger before C2 freeze.

## Gate and preservation

Every full case must finish the fixed counts, all budget checks and noninterference assertions. No learning-accuracy acceptance threshold. Two independent worker processes must produce identical results and gzip traces. Stream every complete incremental audit operation, including local instruction/register/provenance records and snapshots; streaming changes memory residency, not event counts. One sequential worker and the invoking PowerShell watchdog/orchestrator share the runtime 512 MiB process-sum allowance. No helper child is launched by the worker. Build trees are measured separately under 2 GiB. Original mechanics and original audit failure are rerun without editing their sources, and historical artifact hashes must match.

If the original aggregate audit profile fails, preserve it and prospectively document an opt-in diagnostic allowance with full cost estimates and reserve before its validation. This must not change per-VM limits, delivery/instruction budgets or retrospectively relabel C1. No C2 execution or freeze commit is part of this task.
