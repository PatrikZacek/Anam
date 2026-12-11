# ANAM-008D-v2 — interrupted prospective study

**Scientific status: 008_D2_V2_TECHNICALLY_INTERRUPTED. No confirmatory learning conclusion.** The frozen study completed58 of240 primary cases and58 exact independent-process replays. Nine histories are complete; history9 completed L/C/D/F, then N primary was terminated. The remaining181 primary cases were never started. The interrupted N case has no result file and no replay. No replacement histories, budget changes, learner changes or selective reruns were performed.

## Engineering and freeze

The prospective D1B gate passed72 complete development cases and72 exact replays under008D2-I512-A160K-G320K, after preserving the initial A100K failures. Static activation path bounds are44 instructions for C and50 for D;512 is enforced. Maximum development per-VM audit101303 left57633 records after the next1064-row reservation. Neuron programs, update rule, ISA, RAM, topology and atomic replacement were unchanged; only explicit audit-profile validation was added. Full engineering details remain in the immutable D1B report/results.

Prospective freeze commit **6ab3649709fde67622007843da02f89c526b80b4** preceded every scientific case. All347 frozen inputs still match. All632 original file preimages remain available:631 unchanged files and the exact preimage of the one authorized option-validation edit. Historical D1/C2 manifests remain valid. The originally observed engineering PASS is preserved; the post-freeze readiness assessment is **008_D1B_PARTIAL** because the watchdog attribution requirement has an uncovered defect. This does not relabel completed mechanical tests as learning failures.

## Specific blocker

At h9-N-primary the watchdog reported1350356992 B conservative process-sum, exceeding536870912 B, and terminated the worker. Its recorded worker working set was34058240 B and orchestrator/watchdog working set150306816 B. The excess included Outlook (olk), SnippingTool and WebView processes, including a686366720 B WebView process. Those values are the original recorded measurements, not a corrected compliance estimate.

The descendant traversal in scripts/measure008c2.ps1 matches ParentProcessId against numeric PIDs without checking process creation times. The newly observed conhost PID33076 is also retained as the old parent PID by Outlook/SnippingTool processes created on2026-10-20. Their WebView descendants likewise predate the experiment (one starts2026-11-05). The affected worker trace was created2026-11-07T21:11:33.0250558Z. Postmortem OS observations show these older processes still present and prove they cannot be children created by this scientific worker. Windows PID reuse plus stale parent identifiers therefore contaminated the descendant set. The worker was killed after the first sample, about0.285 seconds into its run. There is no recorded learner audit/resource fault establishing that the simulation exhausted memory.

This is an infrastructure attribution failure, not evidence that evidence accumulation fails. Nevertheless the frozen stopping rule was triggered, the trace may be truncated, and the full study cannot be resumed or declared compliant by subtracting unrelated processes after the fact. A corrected monitor must track process generations/creation times (or verified job ownership), validate stale-parent/PID-reuse fixtures and then undergo a separately versioned prospective registration before any new confirmatory execution. No such corrected study was started here.

## Evidence and interpretation

results.json is an execution inventory, not efficacy analysis. analysis.json explicitly has no contrasts, confidence intervals or p-values. Full raw results and complete primary traces for58 completed cases are retained. The interrupted trace is separately preserved byte-for-byte as interrupted-trace.partial.jsonl.gz; it is not appended to the valid complete-trace stream or presented as a complete gzip member. All117 launched scientific-process resource sidecars are retained. Replays are not additional scientific units.

| Required classification | Final conclusion |
|---|---|
| NOISY_PREDICTION_ADVANTAGE | Not evaluated: incomplete registered matrix |
| ISOLATED_EXCEPTION_RESISTANCE | No confirmatory estimate |
| UNANNOUNCED_CHANGE_ADAPTATION | No confirmatory estimate |
| SELECTIVE_ASSOCIATION_RETENTION | No confirmatory estimate |
| CODE_VS_DATA_ADVANTAGE | Not established scientifically |
| CONVENTIONAL_FSM_EQUIVALENCE | Development observations match; full scientific comparison not evaluated |
| RESOURCE_COMPLIANCE | Not certified: process-attribution failure triggered stop |
| EXACT_REPLAY |58/58 completed cases match full results and compressed traces;240-case requirement incomplete |
| AUTONOMOUS_LEARNING_RULE_DISCOVERY | Not demonstrated; fixed developer-authored rule |
| META_LEARNING | Not demonstrated |
| AUTONOMOUS_TOPOLOGY_DISCOVERY | Not tested or demonstrated |

The frozen reproduction document preserves the attempted commands. They are not an instruction to silently continue this failed version. Postmortem export uses scripts/abort008dv2.cjs in a fresh artifact destination/checkout and performs no learner executions or efficacy inference. The frozen successful-study analyzer/publisher were not run on the incomplete matrix.
