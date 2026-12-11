# Experiment 008-C1 — engineering gate failed

**C1_FAIL — C2_NOT_RUN.** Seven mechanics groups passed, but the full-case evidence workload exceeded the inherited 100,000-record audit allowance. The user-required engineering gate therefore did not pass. No scientific histories, target generator, preregistration/freeze commit, primary matrix or FSM comparison were executed or fabricated.

## Measured blocker

The target-independent feasibility fixture runs eight opportunities in each of A/B/C/E/F, with a 32-tick retention interval D after C. Outcomes alternate uniformly by pass rather than implementing the scientific crossed association table. It measures all four context/cue responses on separate clones after each opportunity: 40 opportunities and 160 trajectory probes. It then attempts four final endpoint probes.

The first workload version, which omitted endpoint probes, used 99,967 audit records. It is preserved under `results/experiment-008-c1/budget`; its PASS describes only that explicitly incomplete lower-bound workload. The completed gate attempt is under `gate`, with independent-process replay under `gate-replay`.

| Work | At first final endpoint probe | Original limit |
|---|---:|---:|
| Accepted deliveries, training plus incremental probes | 5,169 | 8,192 |
| VM instructions | 73,600 | 2,000,000 |
| Audit records, including probe result records | **100,451** | **100,000** |

The inherited ledger throws after charging the completed operation, before another probe starts. Thus 160 probes are recorded as completed; the failing 161st probe's work is included in the totals. This is a whole-case ledger failure, not a single machine's audit buffer overflow. Other stage endpoints, causal interventions and timing/distractor robustness assays are not included, so this is still a lower bound on a complete scientific case.

The workload design is an engineering proposal, not a retrospectively frozen C2 protocol. No exposure count, clock, audit cap or learning rule was changed after the failure to manufacture a passing gate. The implementation is preserved for review. The blocker concerns the current full-length diagnostic harness and does not prove that every implementation under these bounds must fail.

## Mechanics evidence

| Group | Result |
|---|---|
| VM-visible context, delayed cue, context expiry, missing context/cue, strict late-response boundary | PASS |
| Independent owners, three coexisting retained parameters, selective overwrite, rest and fast reset, local code provenance | PASS for SC/SSC/DATA |
| Frozen plasticity, removed outcome, outcome after eligibility expiry | PASS |
| Code/configuration reset, synapse reset, cue/context/output cuts, owner removal, no clone leakage | PASS |
| Deliberate third-context capacity exhaustion without aliasing | PASS; two-context limitation explicit |
| Pending-event snapshot/restore and cue-before-context order | PASS |
| Frozen Core and separate owner code | PASS |
| Full-case resource feasibility | **FAIL** |

There are seven named mechanics groups in JSON, plus the separate failing feasibility gate. Each group's exact assertions are in ContextValidation.cs. These are target-independent fixtures, not estimates of crossed-task accuracy. Missing/late-outcome controls do not substitute for the requested registered SHUFFLED scientific condition. The conventional 008-C FSM and all C2 statistical comparisons remain unimplemented/unexecuted after the failed gate.

Code-reset clones lose SC/SSC responses; full RAM reset loses DATA responses, while fast reset preserving DATA parameters retains them. Initial open-synapse reset does not remove the learned response. Owner removal selectively blocks its path while the other owner still responds. This establishes causal components within the implemented graph, not a computational need for multiple neurons.

## Replay and preservation

Independent final-source C1 mechanics processes produced identical results and compressed traces. Trace SHA-256: `173ce8785e5d9be02d4abb58d48ca389d34ad4ae8fa292db85df4bcda0b75739`. The failed resource gate's result and complete progress stream also match exactly between independent processes; result SHA-256: `d0999ecb5740a401bc450c2c3c9469eaf8ec37a2c22313bacb907058f5107b82`.

The 008-A regression passed 25/25 groups and retained decompressed trace SHA-256 `30b0be1abbde9f5206cd6d4d2d6fa5b15f75fc5c128a18c0dc49ccbe8528fe1b`. The 008-B engineering preflight passed using its engineering seed 17; it did not execute the old scientific matrix. Existing selective AnamTests, CoreTests, 003A/B, 004/hardware/teacher-boundary, 005, 007B and 007C groups all exited successfully. These are current-source compatibility regressions; old scientific matrices were not rerun.

All 244 008-B frozen source entries, 145 historical preimages and 16 008-B manifest artifacts match their hashes. The 405 checks include overlaps and are not 405 distinct historical files. The working tree started clean, and all modifications are new untracked 008-C files. No previous tracked source/report was edited; no reset, stash, clean, discard or commit was performed. Existing Anam.sln is preserved. The source bundle contains 346 current source/dependency entries, with binary hashes in its manifest. Development attempts and preimages remain in the evidence directory.

## Resources and 008-B reporting correction

Maximum sampled runtime process-sum working set across engineering, regressions and preflight: **249,204,736 bytes**; conservative sum using watchdog lifetime peak: **249,249,792 bytes**, below 512 MiB. Packaging separately measured **205,893,632 bytes** sampled and **205,897,728 bytes** conservative. Each invocation uses one worker plus the invoking PowerShell watchdog; there is no concurrent scientific orchestrator/helper. Monitoring samples working sets; it is not an OS-enforced hard allocation ceiling. The inherited watchdog records elapsed time but not CPU seconds; CPU usage is **NOT_MEASURED**, not inferred from wall time.

Maximum measured C1 build-tree process-sum working set: **534,994,944 bytes**, separately below the established 2 GiB build guard. Builds use child tracking and include compiler descendants. Source restore is not presented as a measured scientific worker.

The historical 008-B `-Infinity B` compilation figure was an export defect: its packager searched top-level `results` for sidecars located under `results/experiment-008-b-validation`, then took Math.max of an empty selection. The three actual successful measured build sidecars give a maximum sampled process-tree sum of **521,367,552 bytes**. Their exact paths, SHA-256 values, sample counts and available conservative fields are preserved in `Experiment-008-C1-resources.json`. Missing fields remain null. The new reporting helper emits NOT_MEASURED/null for an empty or invalid selection. **The historical 008-B report and results were not rewritten.**

## Required interpretation

| Classification | Conclusion |
|---|---|
| LOCAL_CONTEXT_ACQUISITION | Demonstrated in engineering fixtures only |
| SIMULTANEOUS_ASSOCIATION_RETENTION | Three parameters coexist in fixtures; scientific crossed task not evaluated |
| SELECTIVE_CONTEXTUAL_REVERSAL | Selective overwrite demonstrated in fixtures only |
| TEMPORAL_ASSOCIATION_DEPENDENCE | Missing/late-outcome controls pass; registered contrast not evaluated |
| CODE_MODIFICATION_CAUSALITY | Supported by fixture code reset, executed code and VM provenance |
| SYNAPTIC_PLASTICITY_ADDITIONAL_BENEFIT | Not established |
| CODE_VS_DATA_ADVANTAGE | Not established |
| MULTI_NEURON_CAUSAL_NECESSITY | Components causal in this graph; architectural necessity not established |
| CONVENTIONAL_FSM_EQUIVALENCE | Not evaluated for 008-C; the authored rule is finite-state |
| WITHIN_FAMILY_ROBUSTNESS | Only limited engineering delay/order checks |
| RESOURCE_COMPLIANCE | **FAIL** whole-case audit budget; measured process/build guards pass |
| EXACT_REPLAY | Exact C1 mechanics and failed gate; C2 not run |
| AUTONOMOUS_RULE_DISCOVERY | Not demonstrated; rule developer-authored |
| META_LEARNING | Not demonstrated |
| AUTONOMOUS_TOPOLOGY_DISCOVERY | Not demonstrated; topology fixed |

No conclusion about arbitrary relationship learning, biological learning, meta-learning or representation superiority follows from these fixtures. C2 result, analysis, seed, freeze, trace and manifest files are deliberately absent. See the architecture and reproduction documents for exact mechanisms and commands.
