# Experiment 008-C2 — context-dependent association study

**008_C2_REGISTERED_FUNCTIONAL_CRITERIA_PASS.** Separately: 240/240 primary cases completed, all 240 independent-process replays match complete results and traces, and recorded resource checks passed. These executions contain forty paired history units, not 480 independent samples. C1 and C1B retain their original historical labels.

## Registered results

| Condition | Post-C contextual BA | A after B | B after B | Post-D BA | A unchanged after E | B reversed after E |
|---|---:|---:|---:|---:|---:|---:|
| S0 | 0.500 | 0.500 | 0.500 | 0.500 | 0.500 | 0.500 |
| SC | 1.000 | 1.000 | 1.000 | 1.000 | 1.000 | 1.000 |
| SSC | 1.000 | 1.000 | 1.000 | 1.000 | 1.000 | 1.000 |
| DATA | 1.000 | 1.000 | 1.000 | 1.000 | 1.000 | 1.000 |
| SHUFFLED | 0.500 | 0.500 | 0.500 | 0.500 | 0.500 | 0.500 |
| FSM | 1.000 | 1.000 | 1.000 | 1.000 | 1.000 | 1.000 |

Primary means: [0.5,0.5,0,1]. Stratified whole-history 95% bootstrap intervals: [[0.5,0.5],[0.5,0.5],[0,0],[1,1]]. One-sided exact sign p-values: [9.094947017729282e-13,9.094947017729282e-13,9.094947017729282e-13,9.094947017729282e-13]. Holm-adjusted p-values: [3.637978807091713e-12,3.637978807091713e-12,3.637978807091713e-12,3.637978807091713e-12]. Contrasts, per-history effects, family summaries, false alarms/misses, sensitivity/specificity, late/invalid response rates and latencies are retained in analysis/results JSON. Full trajectory observations remain at the registered two-opportunity resolution; unobserved exact convergence times are not inferred.

Intervals are degenerate where flagged [true,true,true,true]; this expresses identical outcomes under the frozen schedule generator and does not quantify uncertainty outside it. The paired sign tests concern medians, while bootstrap intervals describe means. The prespecified joint criterion was met; technical completion alone did not determine that result.

## What was learned and retained

The table separately reports all-four-cell discrimination, A retained after B, post-rest retention and selective reversal. Each context contains one positive and one negative cue. Remaining silent yields BA 0.5, not task success. Current context, rather than only the most recently trained relation, is necessary to obtain the crossed four-cell scores. All targets were confined to environment/evaluator code; the learner received physical context/cue/outcome events and generic clocks only. Negative examples were event absence through bounded time.

The frozen rule is developer-authored last-observation learning in two local slots per cue owner. It is not autonomous rule discovery. Code-based associations occupy executed CONST operands, DATA occupies local RAM configuration, and FSM uses four explicit retained bits. Program/config reset and path intervention results are reported by condition/stage in diagnosticSummaries, including null controls. Complete mutation owner, PC, event, preimage and later executed-register evidence remain in the streamed traces. Fast state is not silently preserved as long-term storage in probes.

## Representation and architectural interpretation

SC versus DATA: {"differentEndpointHistories":0,"differentTrajectoryHistories":0,"differentTimingRobustnessHistories":0}. SC versus SSC: {"differentEndpointHistories":0,"differentTrajectoryHistories":0,"differentTimingRobustnessHistories":0}. SC versus conventional FSM: {"differentEndpointHistories":0,"differentTrajectoryHistories":0,"differentTimingRobustnessHistories":0}. These count histories with different endpoint, trajectory and timing-robustness observations. Representation-specific lesions can differ by design (e.g. program reset is null in immutable-code models); main behavioral equality is not a claim that every ablation is identical.

Equality, where observed, supports associative behavior but provides no demonstrated necessity or superiority of self-modifying code, active synapses or multiple neurons. Path cuts establish causal roles in this implemented graph, not that one bounded component cannot reproduce it. FSM is independently implemented, receives the same sensory schedule, and never invokes VM code or copies network outputs. No result demonstrates autonomous rule discovery, meta-learning or autonomous topology discovery.

## Robustness and boundaries

Phase/gap grids, unrelated neuron-7 activity, cue-before-context order, semantic identifier rename, physical cue swap without retraining and relearning after swap remain identifiable in the preserved observation order (the two swap branches share a label; see disaggregation below). Unrelated activity on a disconnected neuron is not learned filtering. Semantic rename preserves interfaces and is not physical-channel transfer. Fresh versus retained recovery branches are separately reported, but only final branch scores are available: no precise faster-reacquisition or meta-learning claim follows. Four family summaries do not establish arbitrary task generality.

## Work, resources and replay

| Condition | Maximum deliveries | Maximum work | Maximum audit + evidence |
|---|---:|---:|---:|
| S0 | 6024 | 88362 | 120156 |
| SC | 6160 | 89989 | 122463 |
| SSC | 6160 | 89989 | 122463 |
| DATA | 6160 | 89673 | 121199 |
| SHUFFLED | 6024 | 88490 | 120284 |
| FSM | 6160 | 6160 | 6525 |

VM work means instructions; FSM work means accepted transitions and cannot be treated as equal units. FSM deliveries include attempted envelopes, whereas VM delivered events are accepted activations; trace details retain both transport acceptance and rejection. Every case includes all 40 live opportunities, 32 detached control opportunities and 288 probes. Independent trace recount agrees with the case ledgers. No process boundary resets a case budget.

D200K retains 200,000 aggregate audit/evidence, 100,000 per-VM audit, 8,192 VM deliveries and 2,000,000 VM instructions; FSM has its separately frozen 8,192-delivery/transition allowance. Scientific process-sum maximum: 203579392 B sampled; 219463680 B conservative, versus 536,870,912 B. CPU measurements and sampling gaps are in resource sidecars. Compilation, engineering analysis, scientific analysis and publication each have separate monitored records. Sampling is not an OS hard allocation cap. No GPU, Ollama or model API was used.

Frozen inputs were checked before and after execution. Source and binary bundles preserve uncommitted dependency bytes. Only new C2 files were included in the prospective freeze commit; old uncommitted work was not staged or rewritten. Exact replay excludes CPU/memory sidecars. See reproduction.md for commands and preregistration.md for the complete pre-outcome protocol.

## Explicit interpretation and diagnostic disaggregation

This postrun descriptive section does not alter the registered analysis or criteria. The frozen physical-swap observations use the same intervention label twice. Their preserved order distinguishes before retraining (first four) from after eight B-only retraining opportunities (last four); the aggregate 0.25 BA must not be interpreted as either branch alone. SC: before swap relearning BA 0; after B-only relearning overall BA 0.5, A 0, B 1. Thus physical-channel transfer failed, and B relearned while the untrained swapped A interface remained wrong. Interface-preserving semantic rename BA 1; cue-before-context BA 0.5.

SC program reset reduced BA from 1 to 0.5 after B and E; RAM configuration and synapse reset left BA 1. DATA configuration reset reduced BA to 0.5, while program reset left BA 1. This locates retained experience in code operands for SC/SSC and RAM configuration for DATA. The removed-owner probe removes the currently stimulated cue owner in each detached cell; it is not a single fixed-owner lesion across the whole grid. Missing/cut context, cue or output paths reduced BA to 0.5. Snapshot restore preserved BA 1.

Retained recovery BA 1, fresh recovery BA 0.75; the fresh branch had never learned A and only received B opportunities. This overall difference must not be described as faster B reacquisition or meta-learning. Exact trajectories are resolved only every two opportunities.

| Required interpretation | Result |
|---|---|
| LOCAL_CONTEXT_ACQUISITION | Supported on registered histories; contextual BA 1.0 |
| SIMULTANEOUS_ASSOCIATION_RETENTION | Supported; A and B both 1.0 after B acquisition |
| SELECTIVE_CONTEXTUAL_REVERSAL | Supported; unchanged A and reversed B both 1.0 |
| TEMPORAL_ASSOCIATION_DEPENDENCE | Supported under registered decorrelation; SC 1.0 versus SHUFFLED 0.5 |
| CODE_MODIFICATION_CAUSALITY | Supported for SC/SSC implementation, not representational necessity |
| SYNAPTIC_PLASTICITY_ADDITIONAL_BENEFIT | Not demonstrated; SSC behavior matches SC |
| CODE_VS_DATA_ADVANTAGE | Not demonstrated; DATA behavior matches SC with lower measured VM work |
| MULTI_NEURON_CAUSAL_NECESSITY | Graph components contribute, but necessity over a single equivalent component is not demonstrated |
| CONVENTIONAL_FSM_EQUIVALENCE | Exact endpoint, trajectory and timing-robustness observations match in all 40 histories |
| WITHIN_FAMILY_ROBUSTNESS | Supported for frozen gap/phase/activity grids; reordered and physical-channel transfer fail |
| RESOURCE_COMPLIANCE | PASS under sampled D200K/runtime/build measurements |
| EXACT_REPLAY | PASS, 240 independent result and full-trace comparisons |
| AUTONOMOUS_RULE_DISCOVERY | Not demonstrated; update rule is developer-authored |
| META_LEARNING | Not demonstrated |
| AUTONOMOUS_TOPOLOGY_DISCOVERY | Not tested or demonstrated |

All four primary Holm-adjusted tests passed, but degenerate intervals limit inference to the registered generator. This is evidence for locally executed context-dependent associative state updates, not for a computational capability beyond the matched bounded automaton.

Final resource sidecars: analysis 400805888 B, publication 245956608 B, descriptive export 212885504 B. All include their orchestrator/watchdog process. Prospective commit: 7e38d7fd0afc1c49607df6a02ffbe5dd476ce74d. Final verification preserved all 566 initial file preimages and all 392 frozen inputs.
