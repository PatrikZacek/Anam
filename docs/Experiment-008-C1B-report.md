# Experiment 008-C1B — diagnostic feasibility

**008_C1B_DIAGNOSTIC_FEASIBILITY_PASS, under the new opt-in 008C1B-D200K aggregate diagnostic profile. C2_NOT_RUN.** This is not a retrospective pass of C1 and not scientific confirmation of contextual learning.

## What changed

Only new diagnostic/source/test files were added. Original neuron programs, learning rule, context representation, topology, ISA, RAM, network factory and historical test sources are unchanged. All 538 pre-existing file hashes, including uncommitted C1 work, match. No reset, stash, clean or commit. Branch: experiment/008c1b-diagnostic-budget.

Probes end after both context and eligibility expire and all possible cue-triggered output has drained (default 16 ticks instead of 40). Short/full equivalence passed 128 pairs across representations, phases, gaps and reveal boundaries; seven classification cases retain valid, absent, late and invalid/ambiguous responses. No relevant mutation/output exists in the discarded quiet tail for these fixtures. Full training episodes remain 40 ticks. The optimization is specific to the unchanged program; a changed neural program requires new timing validation.

Trajectory grids are at opportunities 2,4,6 and 8, with the last shared with the stage endpoint. Resolution is two opportunities rather than one. No exact earlier convergence may be inferred. All live and clone work, initialization audit and evidence wrappers are charged to a single case ledger. Streaming limits memory residency and does not reduce counted audit events.

## Complete workload

20 development cases: four non-confirmatory histories × S0/SC/SSC/DATA/SHUFFLED. Each completed all 40 live opportunities, 32 detached diagnostic training opportunities, and 288 probes. The main instance continuously passes through A/B/C/D/E/F, including retention and B-only developmental reversal. One stress history deliberately uses all-positive outcomes to exercise output work, not to establish reversal accuracy.

60 intermediate trajectory probes; 24 stage endpoint probes; 80 causal probes after B/E; 96 phase/gap/distractor probes after D/E; 12 physical-swap/reorder/semantic-rename probes; 16 recovery/fresh/relearning/removed-outcome probes. Fixed extra branches cover eight retained recovery and eight matched fresh recovery opportunities, eight physical-swap relearning opportunities and eight removed-outcome opportunities. None extends the live learner's training.

Program/configuration/synapse reset, context/cue/output path cuts, single-owner removal, missing context/cue and snapshot restore are all exercised. S0 supplies frozen-plasticity exposure. Semantic ID rename leaves physical interfaces unchanged and is not a physical-neuron renumbering test. SHUFFLED moves actual outcomes outside eligibility with matched counts and amplitudes; it does not claim preservation of every inter-event interval. Fingerprints before/after every probe and detached training block verify that diagnostics never alter their source. Evaluations are not passed to neurons or used to choose training.

## Full cost and audit profile

| Representation | Maximum audit + evidence | Maximum instructions | Maximum deliveries |
|---|---:|---:|---:|
| S0 | 121756 | 89482 | 6120 |
| SC | 126338 | 92704 | 6392 |
| SSC | 126338 | 92704 | 6392 |
| DATA | 125074 | 92388 | 6392 |
| SHUFFLED | 122012 | 89738 | 6120 |

| Category | Maximum audit + evidence | Maximum instructions | Maximum deliveries |
|---|---:|---:|---:|
| live | 22621 | 16344 | 1212 |
| trajectory | 17928 | 13458 | 834 |
| endpoint | 7179 | 5388 | 334 |
| causal | 35712 | 26020 | 1848 |
| robustness | 42898 | 31494 | 2164 |

Category maxima can occur in different cases and must not be summed as one observed case. Exact paired category vectors and totals are in results.json. The maximum complete case audit is **126338**, instructions **92704**, deliveries **6392**. An independent streaming analysis reconstructed all 20 primary ledgers from every trace's actual VM instruction/delivery/audit records and evidence wrappers; every category and total agrees.

The original 100,000 aggregate profile failed all 20 cases and is preserved. Before the new validation, operation counts and measured maxima gave a conservative extrapolation of 159,154 audit/evidence records; D200K supplies 25.66% reserve above that estimate. Only aggregate diagnostic audit changes from 100,000 to 200,000. Individual VM audit stays 100,000; case delivery/instruction limits stay 8,192 / 2,000,000; all program, queue, commit and activation bounds are unchanged. No audit was disabled, truncated or discarded.

## Replay, resources and historical reproduction

All four histories have independent-process replay with exact results and gzip trace hashes (20 case pairs). Histories are separate workers; each whole case has one uninterrupted cumulative ledger, so process boundaries cannot reset its allowance. One sequential PowerShell process serves as orchestrator and watchdog; each worker spawns no helpers. All measured process-sum peaks and individual sidecars are in resources.json; compilation is separately measured with compiler descendants under 2 GiB. Runtime limit remains 512 MiB. Sampling is not an OS-enforced hard cap. CPU seconds were not measured by the inherited monitor and are not substituted with wall time.

The unchanged original C1 mechanics trace matches exactly, and the unchanged original failed gate again gives 100,451 audit records with the same deterministic result hash. Window-fixture results/traces also replay exactly. Old failure artifacts and reports are not rewritten.

## Interpretation and remaining C2 work

This pass establishes engineering feasibility of the declared complete VM diagnostic protocol under D200K. It establishes no new learning performance, code-versus-data advantage, synaptic benefit, multi-neuron necessity, autonomous rule discovery, meta-learning or topology discovery. A standalone conventional FSM scientific comparator is not implemented or validated by C1B. It must receive a separate explicit cost ledger and preflight before C2 freeze; it cannot inherit a claim of scientific readiness from this VM-resource result.

An updated C2 preregistration **draft**, including two-opportunity measurement resolution and D200K, accompanies this report. No confirmatory seeds were executed, no scientific freeze commit was created, and C2 remains unauthorized.
