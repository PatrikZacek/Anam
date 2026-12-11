# ANAM — Experiment 007-E: Experience-guided joint synthesis

The broader VM learner demonstrably changes future proposals in response to training feedback. The frozen primary panel solved **0/144 cases**. Experience-guided search advantage is **NOT_ESTABLISHED**; additional behavioral guidance advantage is **NOT_ESTABLISHED**. Functional synthesis, feedback dependence and comparative benefit are separate conclusions.

## Preservation and engineering result

Base: experiment/007d-vm-native-joint-learner. New branch: experiment/007e-experience-guided-synthesis. Preregistration and the complete SHA-derived seed list were committed as dc36c7f before the first confirmatory case. Prior dirty work was retained. All 340 prior artifacts (66 documentation/evidence files and 274 result files) retain their original hashes. Engine/Core/ISA and historical protocol implementations are unchanged. The only existing source integration change adds test-executable dispatch; experiment code is additive.

007-D reproduced in two independent processes, with byte-identical original compressed evidence: accepted candidates 1,2,13,157 and scores 1,2,3,4; final training 4/4 and held-out 16/16. Both programs are VM-authored and atomically published. That restricted 16×16 learner remains an engineering reference, not a matched broad-grammar baseline.

The initial full historical regression suite passed. A later concurrent rerun reached the historical 006F sampled 512 MiB ceiling; an experimental process-local 256 MiB GC heap cap then exhausted memory in 006E's whole-object JSON comparison. These validation retries are separate from scientific cases. Final isolated historical regression status: **PASS_IN_ISOLATED_PROCESS**. Logs are recorded in the validation artifact; no historical tests, memory thresholds or scientific policies were changed to suppress these failures.

## Representation, memory and implementation

The exact 006D vocabulary contains 149 canonical four-byte cells: NOP, MOV, ADD, SUB, GT, CONST, JZ and JMP with the original register/constant/branch restrictions. Each endpoint has three editable cells: 3,307,949 programs and 10,942,526,586,601 ordered pairs. Private analysis validated all sixteen Boolean functions through actual VM execution; only flags/counts/hashes leave that analysis. No witness, ranking or target opcode enters a learner.

The unchanged 132-byte frame is decoded twice into the same scratch space, staged in two owned 132-byte slots and published as one pair. Two 17-byte archive entries fit in RAM 171–199 and 244–248. Each retains six tokens, eight actual output values, exposed aggregate score and a two-byte evaluation identity; valid complete readiness is implicit. RAM 200–243 is the existing 44-byte response. Seven bytes remain unused. The complete byte map is in the feasibility report. All policies retain the same physical eight-neuron/256-byte RAM configuration and fixed I/O routes. Runtime staging stores bytecode only; host histories are audit-only.

A uses a fixed unique 256-candidate affine traversal prefix. B uses eligible recency retention. C replaces the lower-scoring archive slot only on improvement. D additionally admits equal-score behavior distinct from both retained entries. B/C/D share indexed random opportunities, restart, canonical-cell substitution, within-endpoint reorder and one-cell recombination. Parent/donor selection reads VM archive slots; the feedback dependence comes from retention. All complete candidate bytes, decoding, trial calls and strict-improvement commits execute in the VM. Compiled sizes are A 2149, B 3523, C 3537 and D 3806 bytes, below the unchanged 4096 cap.

## Mechanism-level evidence

The information-isolated engineering counterfactual changes only evaluator training labels, with publication disabled on both sides. C first changes its proposed genome at candidate 11; D at candidate 7. A and B preserve identical candidate streams through all 256 attempts. Reward-disabled private-label changes leave complete learner RAM identical. All 2816 engineering random draws match the independent counter oracle. Exact parent/donor bytes, canonical encoding, staging, isolation, bounded occupancy and snapshot continuation passed. This supports H1, independently of H2–H5.

## Frozen primary outcomes

Every task uses twelve seeds, four Boolean training rows and sixteen new raw-value held-out pairs. These held-out inputs test raw-input robustness, not unseen truth-table rows. Invalids and duplicates count toward the fixed 256-candidate cap. Every case has fresh-VM and separate-process exact compressed replay; repeated executions do not enlarge the sample.

| Task | Policy | Solved /12 | Restricted mean attempts | Charged VM instructions | Invalid | Duplicates |
|---|---|---:|---:|---:|---:|---:|
| Half-adder | A — Systematic | 0/12 | 256.00 | 7782006 | 865 | 0 |
| Half-adder | B — Recency | 0/12 | 256.00 | 8094627 | 118 | 957 |
| Half-adder | C — Fitness | 0/12 | 256.00 | 7655700 | 123 | 1419 |
| Half-adder | D — Behavior | 0/12 | 256.00 | 7760269 | 116 | 1180 |
| Half-subtractor | A — Systematic | 0/12 | 256.00 | 7782006 | 865 | 0 |
| Half-subtractor | B — Recency | 0/12 | 256.00 | 8094611 | 118 | 957 |
| Half-subtractor | C — Fitness | 0/12 | 256.00 | 7654021 | 106 | 1434 |
| Half-subtractor | D — Behavior | 0/12 | 256.00 | 7827057 | 120 | 1175 |
| OR + XNOR | A — Systematic | 0/12 | 256.00 | 7781994 | 865 | 0 |
| OR + XNOR | B — Recency | 0/12 | 256.00 | 8094635 | 118 | 957 |
| OR + XNOR | C — Fitness | 0/12 | 256.00 | 7618301 | 111 | 1383 |
| OR + XNOR | D — Behavior | 0/12 | 256.00 | 7744000 | 111 | 1233 |

The engineering decoder oracle covered all 149 canonical byte cells at each of the six endpoint/cell positions. Postrun checks also verified every recorded adaptive random draw and each retained genome/score/behavior against its source evaluation.

The full seed-level evaluation distributions, censor flags, survival medians, trial work and structural/behavioral coverage are in postrun-analysis JSON. Failed cases are not represented as successful 256-step runs. No conditional successful-run mean is used as an uncensored performance estimate.

## Paired inference and resource fairness

Differences below are percentage points in success probability. Exact sign-flip tests swap each seed's three-task policy vector as a cluster; Holm correction covers all six registered comparisons. Intervals use 20000 preregistered seed-cluster bootstrap resamples. A degenerate interval from all-zero observed differences is not evidence of equivalence or a bound on arbitrary tasks.

| Comparison | Difference (pp) | Bootstrap 95% interval (pp) | Exact p | Holm p | Mean VM-work difference |
|---|---:|---|---:|---:|---:|
| C − B | 0.00 | 0.00 to 0.00 | 1.0000 | 1.0000 | -37662.5 |
| D − C | 0.00 | 0.00 to 0.00 | 1.0000 | 1.0000 | 11202.9 |
| D − B | 0.00 | 0.00 to 0.00 | 1.0000 | 1.0000 | -26459.6 |
| B − A | 0.00 | 0.00 to 0.00 | 1.0000 | 1.0000 | 26051.9 |
| C − A | 0.00 | 0.00 to 0.00 | 1.0000 | 1.0000 | -11610.7 |
| D − A | 0.00 | 0.00 to 0.00 | 1.0000 | 1.0000 | -407.8 |

C used about 37,663 fewer VM instructions per failed case than B; D used about 11,203 more than C. These are costs of unsuccessful searches, not measured work-to-solution gains. All discovery comparisons are inconclusive about superiority.

Primary first executions charged 93889227 VM instructions, including 46967218 trial instructions. Peak sampled/process-reported working set across primary batches was 131.59 MiB. First-case CPU measurements sum to 315.19 seconds; mandatory replays and independent processes add work beyond this total. Measurements include case evidence serialization; peak process memory is cumulative within a batch, not per-neuron RAM. The scientific 512 MiB ceiling, 45-second per-case cancellation and 180-second batch timeout were not enlarged. No primary case was dropped or replaced.

B/C/D receive equivalent observations, but D reads behavioral signatures and performs extra comparisons. Candidate counts are therefore reported with instruction costs. The indexed random source is deterministic, biased and correlated; common opportunities do not make later trajectories identical. First divergence, pair overlap, archive turnover and equal-fitness distinct archive episodes are reported separately. The whole product space is enormous relative to 256 proposals; traversal coverage does not establish learned search.

## Controls, fragment provenance and sealed gate

Engineering-only constant-label controls cover no editing, no publication, no aggregate reward, no behavior, no memory, no recombination and the neutral scaffold. Editing/publication/reward/scaffold controls leave no correct installed circuit. Memory/recombination ablations are not assumed to degrade discovery; some controls solve the engineering constant task sooner. These are mechanism checks, not added confirmatory samples or evidence of H2. The no-recombination control substitutes a cell at the same opportunity; no-behavior removes signatures and falls back to fitness retention.

There are 0 correct primary/sealed recombination records. Successful records, when present, include parent/donor IDs and full byte hashes, exact source/destination cells, reconstructed child bytes, actual VM write offsets, behavior novelty and held-out correctness. Structural difference, globally new behavior and complete correctness are not conflated. All candidate ancestry and unsuccessful recombinations remain in the trace. Correct installed circuits are privately reconstructed with either endpoint neutralized and either sensor-zero route removed. Two independent endpoint programs are not described as cooperative distributed computation.

Sealed evaluation status: **SKIPPED_PUBLIC_GATE**. Its independently selected target procedure, new seeds and public half-adder gate were frozen in advance. No archives carry across tasks. Sealed results, if executed, remain separate from the 144 public cases.

## Scientific answers

1. **Q1:** Yes. Retention driven by training feedback changes future proposals, with first divergence measured under identical random opportunities. H1 is demonstrated.
2. **Q2:** NOT_ESTABLISHED. Use C−B paired discovery and charged-work results above; a divergent stream alone is not improved learning.
3. **Q3:** NOT_ESTABLISHED. D−C is the registered test of additional behavioral information; additional computation is charged.
4. **Q4:** NOT_DEMONSTRATED. VM fragment construction is mechanically verified, but only recorded correct recombinations can support functional reuse.
5. **Q5:** The exact same policy implementation operates across all three tasks and twelve seeds. Functional cross-task robustness is NOT_DEMONSTRATED; operating without faults is weaker than solving multiple tasks.
6. **Q6:** Candidate, instruction and information costs are all reported. No general advantage follows unless the paired outcome evidence supports it; common draws cannot remove state-dependent trajectory differences.
7. **Q7:** Representation is adequate at the component level and the bounded joint transport/publication mechanism works. Tiny sampled coverage, the fixed search policy, correlated random opportunities and a two-entry archive are plausible constraints. This design does not independently identify archive capacity or feedback as the dominant cause. More RAM or a larger budget is not justified solely by these failures.
8. **Q8:** Before self-modifying search-strategy experiments, require replicated preregistered gains over matched operators under held-out tasks/seeds and instruction budgets, causal ablations identifying the beneficial mechanism, protected evaluation and publication, and replayable provenance of strategy changes. This experiment uses development-authored rules and does not demonstrate meta-learning.

## Classifications

- ENGINEERING_VALIDITY: VALID_FOR_EXECUTED_CASES
- VM_NATIVE_JOINT_SYNTHESIS: NOT_DEMONSTRATED_ON_PRIMARY_TASKS
- FEEDBACK_DEPENDENT_GENERATION: DEMONSTRATED
- EXPERIENCE_GUIDED_SEARCH_ADVANTAGE: NOT_ESTABLISHED
- BEHAVIOR_GUIDANCE_ADVANTAGE: NOT_ESTABLISHED
- FUNCTIONAL_FRAGMENT_REUSE: NOT_DEMONSTRATED
- CROSS_TASK_ROBUSTNESS: NOT_DEMONSTRATED
- AUTONOMOUS_TOPOLOGY_DISCOVERY: NOT_TESTED
- META_LEARNING: NOT_DEMONSTRATED

## Reproduction

From D:/02_DEV/GIT/Anam, build with dotnet build Anam.sln -m:1 --no-restore. Run dotnet run --project tests/Anam.Tests --no-build for the historical suite, and append -- 007e-engineering for the mechanism checks. Engineering tests write results/007e-engineering.json; use a separate checkout/output copy to preserve original generated results. Run node scripts/run-experiment007e.cjs results/new-007e-reproduction in a fresh output directory. It verifies frozen hashes, runs all public cases twice in separate processes with fresh replay inside each, and conditionally runs sealed cases. Never rerun freeze-experiment007e.cjs on an existing freeze.

Use node scripts/verify-experiment007e.cjs results/007e-baseline-first.json.gz to verify the final manifest and an optional regenerated 007-D trace. Baseline replay command: dotnet run --project tests/Anam.Tests --no-build -- 007d results/new-007d.json.gz. Case evidence is streamed into Experiment-007-E-traces.json.gz. A separately executed consolidation from independent-process scientific traces reproduced the entire 79,254,435-byte compressed artifact exactly (SHA-256 F3E42C945B6F5512EA14394C15776B22B78D4A1F50BDD9433FD0C002986AF079); the manifest records frozen sources, prior artifact preservation and final evidence hashes. The analysis/report scripts are read-only with respect to learners and may be applied only after COMPLETE.json. No CPU/GPU model service is used.
