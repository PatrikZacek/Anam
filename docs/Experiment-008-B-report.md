# Experiment 008-B — fixed local association rule on registered histories

**008_B_DECLARED_SEQUENCE_LEARNING_CRITERIA_PASS.** The registered conjunctive criteria were met. All 960 cases completed across 40 independent histories; 40 independent-process replays reproduced every complete seed result and compressed trace exactly. These are 1,920 case executions, not 1,920 independent observations.

Primary paired SSC − S0 post-retention balanced-accuracy difference: **0.500**, 95% whole-history bootstrap CI **[0.500, 0.500]**. SSC balanced accuracy 100.0% versus S0 50.0%. Nonpredictive-cue false-alarm rate 0.0%; observed silence false alarms 0. Reversal balanced accuracy after 24 opportunities 100.0%. Paired SSC minus temporally shuffled SSC 0.500, 95% CI [0.500, 0.500].

## Scope of the result

The endpoint bootstrap intervals are degenerate because all forty histories had the same final endpoint scores. They do not quantify uncertainty outside this frozen, simple schedule generator. S0 reaches 50% balanced accuracy by remaining silent (zero sensitivity, perfect specificity), not by guessing.

This is evidence about a **developer-authored bounded association rule**, using unchanged 008-A neuron programs and Engine. It does not demonstrate autonomous rule discovery, learned topology, biological fidelity, glial benefit or general intelligence. The learner observes real cue/outcome sequences; no expected answer, reward, phase or code fragment enters its VM.

The assay scores immediate cue-triggered responses before a hypothetical outcome. It does **not** establish learning of outcome delay or arbitrary sequential prediction. The held-out gap/phase table is reported, but identical gap results cannot be called discovery of temporal structure. The training relation and its reversal are the narrow scientific target.

The fixed-code RAM reference matched SSC on all main and encoding-swap metrics: true. The independent single bounded conventional state machine matched all observed readouts and local transitions: true. ID relabeling with preserved interfaces matched SSC: true. Code representation and multiple neurons are therefore not shown necessary or superior. SC and SSC also have identical endpoint scores here: no additional synaptic advantage is demonstrated. Swapping cue channels without retraining gives 0% balanced accuracy in the adaptive conditions, exposing dependence on the learned physical cue mapping. Cue-channel swapping is reported separately and does not receive a host remapping to the correct answer.

## Full registered matrix

Values are mean balanced accuracies over 40 matched histories. Secondary per-cell confidence intervals, costs, censored adaptation counts and phase/gap results are in results.json. ChangedCommits and SynapseRequests count the live trained instance; delivery/instruction/audit totals additionally charge all diagnostic clones. Clone edits are retained in the raw probe evidence. The DATA implementation has extra VM bookkeeping; its higher instruction count is not evidence of an intrinsic efficiency advantage of code representation.

| Condition | Paired post-rest | Shuffled | Neutral | Rest | Reversal | Cue encoding swapped |
|---|---:|---:|---:|---:|---:|---:|
| S0 | 50.0% | 50.0% | 50.0% | 50.0% | 50.0% | 50.0% |
| SS | 50.0% | 50.0% | 50.0% | 50.0% | 50.0% | 50.0% |
| SC | 100.0% | 50.0% | 50.0% | 50.0% | 100.0% | 0.0% |
| SSC | 100.0% | 50.0% | 50.0% | 50.0% | 100.0% | 0.0% |
| DATA | 100.0% | 50.0% | 50.0% | 50.0% | 100.0% | 0.0% |
| SSC_RENAMED | 100.0% | 50.0% | 50.0% | 50.0% | 100.0% | 0.0% |

## Causal localization

Resets act only on disconnected quiescent clones. Main probes retain working RAM; the RAM ablation clears eligibility/evidence/window/cooldown while preserving code, synapses and DATA configuration bytes. Program reset is a no-op for DATA; data-config reset is a no-op for code-based conditions. Initial synapses are open, so synapse reset need not remove a code-mediated response. Null interventions remain in the table.

| Representation | Stage | Reset/intervention | Balanced accuracy | 95% CI |
|---|---|---|---:|---|
| SSC | acquisition | ram | 100.0% | [1.000, 1.000] |
| SSC | acquisition | program | 50.0% | [0.500, 0.500] |
| SSC | acquisition | synapse | 100.0% | [1.000, 1.000] |
| SSC | acquisition | both | 50.0% | [0.500, 0.500] |
| SSC | acquisition | cut | 50.0% | [0.500, 0.500] |
| SSC | acquisition | remove | 50.0% | [0.500, 0.500] |
| SSC | acquisition | data-config | 100.0% | [1.000, 1.000] |
| SSC | reversal | ram | 100.0% | [1.000, 1.000] |
| SSC | reversal | program | 50.0% | [0.500, 0.500] |
| SSC | reversal | synapse | 100.0% | [1.000, 1.000] |
| SSC | reversal | both | 50.0% | [0.500, 0.500] |
| SSC | reversal | cut | 50.0% | [0.500, 0.500] |
| SSC | reversal | remove | 50.0% | [0.500, 0.500] |
| SSC | reversal | data-config | 100.0% | [1.000, 1.000] |
| DATA | acquisition | ram | 100.0% | [1.000, 1.000] |
| DATA | acquisition | program | 100.0% | [1.000, 1.000] |
| DATA | acquisition | synapse | 100.0% | [1.000, 1.000] |
| DATA | acquisition | both | 100.0% | [1.000, 1.000] |
| DATA | acquisition | cut | 50.0% | [0.500, 0.500] |
| DATA | acquisition | remove | 50.0% | [0.500, 0.500] |
| DATA | acquisition | data-config | 50.0% | [0.500, 0.500] |
| DATA | reversal | ram | 100.0% | [1.000, 1.000] |
| DATA | reversal | program | 100.0% | [1.000, 1.000] |
| DATA | reversal | synapse | 100.0% | [1.000, 1.000] |
| DATA | reversal | both | 100.0% | [1.000, 1.000] |
| DATA | reversal | cut | 50.0% | [0.500, 0.500] |
| DATA | reversal | remove | 50.0% | [0.500, 0.500] |
| DATA | reversal | data-config | 50.0% | [0.500, 0.500] |

## Provenance, validation and resources

The source/analysis/schedule freeze preceded every registered VM execution. Engineering preflight used seed 17 only. Schedule validation covers every registered history and proves that shuffled outcomes preserve counts, amplitudes, duration and clock phases while lying outside all cue eligibility windows. Earlier draft schedules, compression variants and their preflight outputs are retained as development evidence; only registered-schedules.json was used for the scientific specification. No scientific seed was replaced or rerun after a failure.

The existing 008-A engineering suite passed and reproduced its decompressed trace exactly: 30b0be1abbde9f5206cd6d4d2d6fa5b15f75fc5c128a18c0dc49ccbe8528fe1b. Source preimages verify the Engine and 008-A neuron programs are unchanged. 145 historical files retain their original hashes. All prior working-tree changes were preserved; no reset, stash, clean or commit was used. Branch: experiment/008b-sequence-learning-validation.

Maximum scientific sampled process-sum working set: 213250048 B (203.37 MiB); conservative sum using watchdog lifetime peak: 240226304 B. Limit 512 MiB. Requested sampling period 25 ms; maximum observed scientific gap 80.12 ms. Each worker has a 180-second outer deadline and 170-second internal cancellation. The watchdog and worker are counted together. Sampling is not an OS-enforced allocation cap. Per-case maxima, including all diagnostic clones' incremental work: 3082 deliveries, 56594 VM instructions, 72594 audit records.

Measured build-tree process-sum maximum: -Infinity B, reported separately under the predeclared 2 GiB compilation guard. The initial development compilation was uninstrumented and has no claimed peak. Final build, preflight, statistical tests, scientific processes, analysis and export have separate sidecars. No GPU, Ollama, external model or system configuration change was used.

## Reproduction and artifacts

See [reproduction commands](Experiment-008-B-reproduction.md) and [frozen protocol](Experiment-008-B-preregistration.md). results.json contains the complete registered analysis, including negative/null cells, uncertainty, work and each seed's exact replay hashes. traces.jsonl.gz concatenates primary gzip members; after decompression it is JSON Lines, not one JSON array. Source JSONL is streamed with paths, contents and hashes. Full per-process outputs and both primary/replay traces are retained under results/experiment-008-b-validation. Resource metadata is outside deterministic trace hashes.

The earlier proposal remains an unchanged historical NOT RUN document; this report records the subsequently authorized execution. No follow-on experiment is launched automatically.

Post-run export note: the first packaging process completed the report, source bundle and combined trace, then failed while trying to hash its own still-open stderr file (EBUSY). Its resource/exit record is preserved. Finalization excludes active process log files and creates the remaining manifest after verifying completed artifacts. No scientific case, analysis value or frozen source was changed or rerun to repair packaging. The source archive retains the pre-fix packaging helper; the manifest separately hashes the final post-freeze helpers.
