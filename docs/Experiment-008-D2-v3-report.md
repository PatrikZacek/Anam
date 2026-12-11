# ANAM-008D-v3 — prospective noisy evidence learning

**Engineering: 008_D3_ENGINEERING_PASS. Scientific execution: SCIENCE_COMPLETE.** All240 primary cases and240 independent-process replays completed; full result and compressed trace hashes match. The statistical units are40 paired histories, not480 process runs or583680 evaluator draws. Scientific conclusions below are separate from resource and replay success.

## Registered effects

| Condition | Stationary sampled accuracy | Expected accuracy | Majority accuracy | Joint readiness/exception stability | Reversal checkpoints | A preservation | Cumulative realized loss |
|---|---:|---:|---:|---:|---:|---:|---:|
| L | 0.7057 | 0.7075 | 0.8417 | 0.0000 | 0.8099 | 0.6250 | 0.3252 |
| C | 0.7960 | 0.7969 | 0.9938 | 0.9812 | 0.6917 | 0.9927 | 0.2612 |
| D | 0.7960 | 0.7969 | 0.9938 | 0.9812 | 0.6917 | 0.9927 | 0.2612 |
| F | 0.7960 | 0.7969 | 0.9938 | 0.9812 | 0.6917 | 0.9927 | 0.2612 |
| N | 0.5011 | 0.5000 | 0.5000 | 0.0000 | 0.5000 | 0.5000 | 0.5067 |
| S | 0.5011 | 0.5000 | 0.5000 | 0.5000 | 0.5000 | 0.5000 | 0.5067 |

C-L mean effects in registered order: [0.0903645833333333,0.98125,-0.11822916666666668,0.36770833333333336]. Whole-history stratified95% intervals: [[0.07187499999999997,0.1095052083333333],[0.9625,1],[-0.15625000000000006,-0.08229166666666665],[0.29947916666666663,0.4390625]]. Two-sided exact sign p-values: [5.820766091346741e-11,1.8189894035458565e-12,4.176981747150421e-7,1.8189894035458565e-12]. Holm-adjusted p-values: [1.1641532182693481e-10,7.275957614183426e-12,4.176981747150421e-7,7.275957614183426e-12]. Per-history effects and family summaries are in analysis JSON. Sign tests concern paired medians; bootstrap intervals describe means. Degenerate interval flags: [false,false,false,false]; they do not quantify uncertainty outside this generator. A nonsignificant difference does not establish equivalence.

The four positive-advantage decisions are [true,true,false,true] under the frozen rule: positive mean, lower95% bound above0 and Holm p<=.05. No outcome-dependent criterion was substituted. Analytical expected performance and majority-direction correctness were not used to replace a failed sampled-outcome hypothesis. A correct majority predictor is expected to score85% or75% against noisy events in the corresponding family, not100%. Legitimate exceptions are not by themselves evidence of broken learning.

## Stability, adaptation and selectivity

Exception measurements include exact evidence and predictions before/after one isolated contradiction, with separate initial-confidence flags. The primary stability metric is joint initial correctness/nonzero evidence and retained correctness; initially wrong or neutral silent learners get no credit. Learned negative evidence is distinguished from an always-silent neutral state. The confident-cell and direction-specific breakdown is in interpretation JSON.

Reversal checkpoints are spaced two opportunities apart. First observed prediction changes and first new-majority predictions are interval-censored; already-new predictions at the change baseline are left-censored at0. Persistence requires three consecutive measured correct checkpoints, and endpoint failures remain counted. [{"condition":"L","endpointNonadapted":10,"totalAssociations":80,"threeCheckpointPersistence":72,"alreadyNewAtBaseline":15,"confidentExceptionCells":0,"confidentRetained":0,"notConfidentCells":160,"positiveMajorityRetained":0,"negativeMajorityRetained":0},{"condition":"C","endpointNonadapted":4,"totalAssociations":80,"threeCheckpointPersistence":70,"alreadyNewAtBaseline":0,"confidentExceptionCells":156,"confidentRetained":156,"notConfidentCells":4,"positiveMajorityRetained":0.9625,"negativeMajorityRetained":1},{"condition":"D","endpointNonadapted":4,"totalAssociations":80,"threeCheckpointPersistence":70,"alreadyNewAtBaseline":0,"confidentExceptionCells":156,"confidentRetained":156,"notConfidentCells":4,"positiveMajorityRetained":0.9625,"negativeMajorityRetained":1},{"condition":"F","endpointNonadapted":4,"totalAssociations":80,"threeCheckpointPersistence":70,"alreadyNewAtBaseline":0,"confidentExceptionCells":156,"confidentRetained":156,"notConfidentCells":4,"positiveMajorityRetained":0.9625,"negativeMajorityRetained":1},{"condition":"N","endpointNonadapted":40,"totalAssociations":80,"threeCheckpointPersistence":40,"alreadyNewAtBaseline":40,"confidentExceptionCells":0,"confidentRetained":0,"notConfidentCells":160,"positiveMajorityRetained":0,"negativeMajorityRetained":0},{"condition":"S","endpointNonadapted":40,"totalAssociations":80,"threeCheckpointPersistence":40,"alreadyNewAtBaseline":40,"confidentExceptionCells":80,"confidentRetained":80,"notConfidentCells":80,"positiveMajorityRetained":0,"negativeMajorityRetained":1}]

A continues to receive its own noisy observations while B changes. The preservation metric is operational concurrent retention, not an estimate that attributes every A flip to interference from B. All four association identities and their observed changes are retained separately in each case's metrics. No global sign-flip shortcut is scored as selective success.

Cumulative realized loss across all112 stationary/change cue predictions was C=0.2611607142857143, L=0.3252232142857142; expected loss C=0.26361607142857124, L=0.3215401785714284. This combined description includes both stability and adaptation costs, rather than selecting the more favorable regime.

## Representation and causal limits

C/D and C/F observed nonlesion behavior comparison: {"D":{"differentHistories":[]},"F":{"differentHistories":[]}}. Comparison includes all live predictions/evidence trajectories and nonlesion probe evidence, responses and timing. Exact observed equality supports equivalent implementation of the fixed rule on these histories; it is not proof of general machine equivalence. Program/config reset and missing-context/snapshot probes remain in the complete raw case results and traces. Code commits have issuing owner/PC/preimage, and later operand execution is independently counted. D retains four evidence bytes in RAM; C retains four executed code operands. Seven states per cell give7^4=2401 reachable evidence configurations, about11.23 effective bits, with four physical evidence bytes; L has four effective last-outcome bits.

Positive C-L effects, if present, support the utility of this developer-authored accumulator rule. They do not establish that executable self-modification is required. VM instruction-count differences between C and D describe these implementations; they are not automatically fundamental computational efficiency differences. FSM uses independent bounded state transitions, never calls the VM or receives probabilities, phase labels, target tables or scores. Its1138-byte logical capacity excludes CLR overhead; the neural substrate retains eight256-byte RAMs and unchanged4096-byte code capacity per neuron. Process memory includes actual managed/runtime overhead.

## Work and resources

| Condition | Max deliveries | Mean work | Max audit+evidence | Max per-VM audit | Mean primary worker CPU ms |
|---|---:|---:|---:|---:|---:|
| L | 5678 | 81945.1 | 111994 | 85351 | 1188.7 |
| C | 5655 | 82085.3 | 111851 | 85221 | 1204.3 |
| D | 5655 | 96705.1 | 125851 | 96300 | 1308.6 |
| F | 5655 | 5609.6 | 5974 | 0 | 261.3 |
| N | 5542 | 76377.8 | 104784 | 80354 | 1112.1 |
| S | 5542 | 81096.7 | 110422 | 84436 | 1207.0 |

VM work is executed instructions; F work is accepted transitions. These are not interchangeable units. Audit/commits and RAM-change counts include detached diagnostics and are not independent learning samples. Every case contains160 live episodes,4 detached training episodes,76 measured probes and2432 evaluator-only outcomes. The full traces independently reproduce per-category accounting for acquisition, stationary exposure, exception, reversal, retention, causal/repeatability probes, held-out work and infrastructure. Replays have separate CPU/memory/work evidence and do not reset any case ledger.

Profile008D2-I512-A160K-G320K: enforced512 instructions/activation,160000 audit rows per VM,320000 aggregate audit/evidence,8192 cumulative deliveries,2000000 VM instructions. No learner RAM, program length, event capacity or training budget was increased. Scientific runtime conservative process-sum peak 341561344 B versus536870912 B. Analysis/publication/finalization measurements and separately measured2 GiB builds are in resource sidecars. Monitors include orchestrator/watchdog, worker and discovered children; working-set sampling can miss transients and is not an OS hard allocation cap.

The initial100K candidate failed three DATA development workloads and is preserved. The original D1 blocker remains reproducible with default limits; historical C2/D1 artifacts were not overwritten. The only existing source change is explicit opt-in audit validation, whose exact preimage is retained. Neuron programs and update semantics are unchanged. Source/dependency and binary bundles preserve the prospective freeze even where historical dependencies were uncommitted.

## Required interpretation

| Classification | Conclusion |
|---|---|
| NOISY_PREDICTION_ADVANTAGE | Supported C>L by registered sampled-outcome contrast |
| ISOLATED_EXCEPTION_RESISTANCE | C-L registered positive advantage: true; see initial-confidence and direction breakdown |
| UNANNOUNCED_CHANGE_ADAPTATION | Measured with endpoint failures and persistence censoring; C-L positive advantage: false |
| SELECTIVE_ASSOCIATION_RETENTION | Measured per identity under continuing A exposure; C-L positive advantage: true |
| CODE_VS_DATA_ADVANTAGE | No demonstrated capability advantage; implementation work differences reported separately |
| CONVENTIONAL_FSM_EQUIVALENCE | Observed differences recorded above; no general architectural equivalence theorem |
| RESOURCE_COMPLIANCE | PASS for the registered versioned profile and measured process limits |
| EXACT_REPLAY | PASS240/240 primary cases, complete results and compressed traces |
| AUTONOMOUS_LEARNING_RULE_DISCOVERY | Not demonstrated; rule supplied by developer |
| META_LEARNING | Not demonstrated |
| AUTONOMOUS_TOPOLOGY_DISCOVERY | Not tested or demonstrated |

See preregistration for fixed hypotheses and censoring, reproduction for commands, and results/analysis for every paired history. Within-generator stochastic evidence does not establish arbitrary-task, biological or autonomous-rule learning.

## Version isolation and corrected watchdog

V2 remains technically interrupted with58 completed cases; none of those observations are pooled into v3. V3 has forty fresh SHA-256 histories and an independent prospective freeze commit f86627fa9000e21847aec6277be60d32141c3735. The learning rule, capacity, episode budgets, representation implementations and statistical tests were not changed to improve benchmark results. The PID-plus-birth-time monitor rejects stale parent generations, validates chronology and rechecks identity before memory reads or individual process termination. Actual v2 process topology, synthetic PID reuse, and live child/resource/timeout fixtures passed before this freeze. Monitoring remains sampled, not an OS hard allocation cap.

Final verification preserved all679 pre-existing file preimages and every v2 frozen input/artifact; all361 v3 frozen inputs also match. Analysis process-sum peak 395358208 B; publication 188448768 B. Finalization is measured separately in results/experiment-008-d2-v3-finalization.resources.json.
