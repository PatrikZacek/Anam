# ANAM — Experiment 006F: Robustness of Compositional Synthesis

Date: 2026-11-05. Branch: experiment/006f-composition-robustness. Base: experiment/006e-semantic-synthesis. This study preserves original 006E evidence and separates replication, comparative performance and architectural limitations.

- **ENGINEERING_VALIDITY: VALID_FOR_EXECUTED_0_AND_2_ENTRY_CONDITIONS**
- **FUNCTIONAL_RECOMBINATION_REPLICATION: MILESTONE_MET**
- **COMPARATIVE_SEARCH_ADVANTAGE: NOT_ESTABLISHED**
- **CROSS_FUNCTION_ROBUSTNESS: PREDECLARED_MILESTONE_MET**
- **META_LEARNING: NOT_DEMONSTRATED**
- **EXPANDED_ARCHIVE_CAPACITY: BLOCKED_4_AND_8_ENTRIES**

## Engineering audit and source preservation

The original solution built with zero warnings/errors and the full regression executable passed. Unchanged 006E was independently executed: all 91 learner cases, their fresh-machine exact replays and seven host baselines reproduced. The complete gzip SHA-256 matched E5B041A43BF20C03F2B19F7210354ACE7438E01AF9C428674634FCF57E824CF0. This verifies original candidate/parent identities, VM construction sites, training/held-out outputs, ablations, commits and freeze evidence without modifying old experiments. Requested discoveries reproduced at OR novelty/49003=50, OR systematic/17011=145, AND novelty/6107=129, XNOR reuse/6108=62. Original 183 manifest entries and 28 prior files passed integrity verification before work. The original frozen source is retained at the Git base; only additive CLI/test dispatch integration changes existing source files. Engine and Core source remain byte-identical.

006F engineering tests cover exact counter values through episode 256, bounds, feedback isolation, distinct retained observations, construction sites, retained-parent lineage, VM trial isolation, no-code/no-structure/no-feedback/teacher-only controls, empty-archive observation matching, systematic-bytecode compatibility and exact replay. Separate private grammar analysis verified all eight primary/secondary targets with 16/16 actual VM outputs; no witness bytes enter a learner.

## Memory feasibility

The actual staged frame occupies bytes 0–131. Two 16-byte descriptors occupy 132–163; response 171–182; lineage/structure 183–191; transaction descriptor 192–204; archive bookkeeping 205–208. Remaining counters, decoder temporaries and installed-best state are enumerated in preregistration. There are 28 unassigned bytes (30 only if reserved rejection counters are reclaimed). Four descriptors require 32 additional bytes and need repacking; eight require 96 extra, and frame plus archive already occupies 260 bytes. The VM limits RAM to 256, uses byte addresses/registers and byte transaction pointers/lengths. Enlarging arrays alone cannot provide addressability. A banked/wider contract would change shared VM and transaction semantics. This implementation therefore reports expanded capacity BLOCKED, rather than introducing that redesign or a host archive. Four-entry repacking was not implemented; it is not proved impossible. All executed conditions use identical 8×256-byte physical RAM. No optimum over the requested 0/2/4/8 capacities can be inferred.

## Frozen design and execution

The preregistered primary matrix is 4 original policies ×4 functions ×12 seeds =192 cases. Separate controlled study: 384 cases at capacity 0/2, with common indexed random slots and original FIFO versus generic fitness-and-diversity retention. Separate secondary study:192 fresh-start cases on NAND/NOR/implication/reverse implication, with independent seeds. Exact completion and independent reproduction status: {"primary":{"Expected":192,"Completed":192,"IndependentFullReplay":true},"controlled":{"Expected":384,"Completed":384,"IndependentFullReplay":true},"transfer":{"Expected":192,"Completed":192,"IndependentFullReplay":true}}. Extra causal-control cases do not increase primary/factorial sample sizes.

Each case is capped at 256 attempts, counting invalids and duplicates; unsolved runs are censored. Each case compares a fresh exact replay. Each study is independently repeated in separate bounded processes, with matching compressed batch hashes. The consolidated trace SHA-256 is A4A31086C1F9465E054A3746731AF4C3F45EA86DF7D33FD17DD2D37A1D30094C. Timing and memory vary and are excluded from traces. Primary/controlled/secondary remain separate throughout.

## Results by configuration

| Study | Configuration | Solved | Genuine compositions | Recombination attempts | VM instructions |
| --- | --- | ---: | ---: | ---: | ---: |
| primary | systematic/full/none | 10/48 | 0 | 0 | 15347577 |
| primary | novelty/full/fifo-006e | 12/48 | 0 | 0 | 16545929 |
| primary | reuse/full/fifo-006e | 2/48 | 2 | 8931 | 18012467 |
| primary | semantic/full/fifo-006e | 10/48 | 2 | 2846 | 17390222 |
| controlled | novelty/full/fifo-006e | 8/48 | 0 | 0 | 18908075 |
| controlled | reuse/full/fifo-006e | 4/48 | 3 | 9013 | 20701884 |
| controlled | semantic/full/fifo-006e | 4/48 | 0 | 2917 | 19814124 |
| controlled | semantic/no-memory/fifo-006e | 5/48 | 0 | 0 | 17132709 |
| controlled | semantic/no-recombination/fifo-006e | 8/48 | 0 | 0 | 18908075 |
| controlled | semantic/no-novelty/fifo-006e | 4/48 | 0 | 2892 | 19501294 |
| controlled | semantic/aggregate-only/fifo-006e | 5/48 | 0 | 0 | 17153299 |
| controlled | semantic/full/fitness-diversity-v1 | 5/48 | 0 | 2904 | 19617694 |
| transfer | systematic/full/none | 12/48 | 0 | 0 | 14581111 |
| transfer | novelty/full/fifo-006e | 8/48 | 0 | 0 | 16378640 |
| transfer | reuse/full/fifo-006e | 5/48 | 3 | 8546 | 17592407 |
| transfer | semantic/full/fifo-006e | 9/48 | 0 | 2847 | 17303273 |

Primary per-function replication:

| Function | Policy | Solved | Genuine compositions | Genuine seeds |
| --- | --- | ---: | ---: | --- |
| AND | systematic | 8/12 | 0 | — |
| OR | systematic | 2/12 | 0 | — |
| XOR | systematic | 0/12 | 0 | — |
| XNOR | systematic | 0/12 | 0 | — |
| AND | novelty | 8/12 | 0 | — |
| OR | novelty | 4/12 | 0 | — |
| XOR | novelty | 0/12 | 0 | — |
| XNOR | novelty | 0/12 | 0 | — |
| AND | reuse | 2/12 | 2 | 57760, 40224 |
| OR | reuse | 0/12 | 0 | — |
| XOR | reuse | 0/12 | 0 | — |
| XNOR | reuse | 0/12 | 0 | — |
| AND | semantic | 6/12 | 0 | — |
| OR | semantic | 2/12 | 1 | 35153 |
| XOR | semantic | 1/12 | 1 | 35153 |
| XNOR | semantic | 1/12 | 0 | — |

## Paired uncertainty

Differences are percentage points in solved fraction. Intervals resample twelve seed clusters, keeping each seed's four functions together. Exact aggregate permutation tests swap the paired policy labels for a whole seed cluster. Holm correction covers six primary comparisons. Per-function exact McNemar tests with Holm correction over 24 tests are in postrun-analysis JSON. These estimates describe the fixed Boolean task panel, not arbitrary computational tasks. Conditional solved evaluation/VM counts are reported per case, not used as uncensored averages.

| A − B | Difference | 95% cluster bootstrap interval (pp) | Exact p | Holm p |
| --- | ---: | --- | ---: | ---: |
| systematic − novelty | -4.2 pp | -14.6 to 8.3 | 0.7266 | 1.0000 |
| systematic − reuse | 16.7 pp | 2.1 to 29.2 | 0.0762 | 0.3125 |
| systematic − semantic | 0.0 pp | -14.6 to 14.6 | 1.0000 | 1.0000 |
| novelty − reuse | 20.8 pp | 10.4 to 31.3 | 0.0078 | 0.0469 |
| novelty − semantic | 4.2 pp | -6.3 to 14.6 | 0.6875 | 1.0000 |
| reuse − semantic | -16.7 pp | -31.3 to -4.2 | 0.0625 | 0.3125 |

Separate controlled comparisons use counter-v1 semantic/full/FIFO as reference. Intervals are exploratory seed-cluster bootstrap intervals; these are not pooled into primary significance tests. A positive difference favors the reference.

| Other configuration | Reference-only solves | Other-only solves | Difference (pp) | Exploratory 95% interval (pp) |
| --- | ---: | ---: | ---: | --- |
| novelty/full/fifo-006e | 1 | 5 | -8.3 | -18.8 to 0.0 |
| reuse/full/fifo-006e | 3 | 3 | 0.0 | -6.3 to 6.3 |
| semantic/no-memory/fifo-006e | 3 | 4 | -2.1 | -10.4 to 6.3 |
| semantic/no-recombination/fifo-006e | 1 | 5 | -8.3 | -18.8 to 0.0 |
| semantic/no-novelty/fifo-006e | 3 | 3 | 0.0 | -8.3 to 8.3 |
| semantic/aggregate-only/fifo-006e | 3 | 4 | -2.1 | -10.4 to 6.3 |
| semantic/full/fitness-diversity-v1 | 2 | 3 | -2.1 | -8.3 to 4.2 |

## Composition provenance and controls

Genuine composition requires two different valid IDs already in the archive, exact donor-cell provenance, child behavior different from both parents, VM commit, training 4/4, held-out 16/16, replay, frozen Core and ablation degradation. Restart and substitution successes are separately classified. Self-donation remains in denominators but is never credited as meaningful composition. Full candidate bytes, hashes, origins, construction offsets, pre/post archives and observations are retained in traces. Globally new behavior is counted separately from difference from both parents.

| Study | Function | Seed | Configuration | Evaluation | Parent/donor IDs | Cell | Donor-restored ablation |
| --- | --- | ---: | --- | ---: | --- | ---: | ---: |
| primary | AND | 57760 | reuse/full/fifo-006e | 92 | 75/89 | 1 | 12/16 |
| primary | AND | 40224 | reuse/full/fifo-006e | 46 | 45/41 | 0 | 12/16 |
| primary | OR | 35153 | semantic/full/fifo-006e | 228 | 227/219 | 1 | 8/16 |
| primary | XOR | 35153 | semantic/full/fifo-006e | 236 | 232/233 | 0 | 12/16 |
| controlled | XNOR | 57760 | reuse/full/fifo-006e | 160 | 132/157 | 0 | 8/16 |
| controlled | AND | 40224 | reuse/full/fifo-006e | 230 | 229/205 | 2 | 8/16 |
| controlled | OR | 35153 | reuse/full/fifo-006e | 250 | 249/243 | 1 | 12/16 |
| transfer | Implication | 22439 | reuse/full/fifo-006e | 104 | 93/99 | 1 | 12/16 |
| transfer | NOR | 64918 | reuse/full/fifo-006e | 92 | 65/89 | 2 | 8/16 |
| transfer | NOR | 64663 | reuse/full/fifo-006e | 92 | 65/89 | 2 | 8/16 |

Every qualifying new recombination success triggers the relevant no-code/no-structure/no-feedback/teacher-only runs. These and computation/donor-fragment ablations are recorded per case. No-feedback can evaluate an uninstalled perfect candidate; only committed solutions count. No host candidate selection or post-freeze Core action is allowed.

## Randomness, archive behavior and efficiency

Primary A/B/C/D preserve original schedules and candidate generation. Their random-consumption confound is retained and disclosed. Controlled variants reserve seven VM-computed counter-indexed draws every episode. Domain, formula, slots and bias are preregistered; host code audits but never supplies candidates. Per-pair first divergence, candidate overlap, stream lengths and unique coverage are in postrun-analysis. Common random values do not ensure equal candidates once archive states differ.

Fitness-diversity keeps only distinct valid behavior, fills empty slots, and at capacity admits only strictly better fitness than the lowest slot (ties choose lower slot index). It preserves the global installed best separately. It can prevent useful equal/lower-fitness history from replacing entries. No tuning followed outcomes. Each case reports occupancy, evictions, equal-fitness distinct retention, repeated parent selection, self-donation, improvement of child over base parent, novelty/composition yields and archive bytes. Zero-byte efficiency is null. Additional information and VM work are not free advantages.

No-memory versus aggregate-only candidate streams matched in 48/48 paired controlled instances. This checks the effect of exposing observations that the empty-archive learner does not use; their VM instruction costs remain separately recorded. Legacy Core installation descriptions retain their 006E wording in versioned variants; frozen compiled source/hash and explicit per-case RandomSource metadata identify the actual policy.

CPU and sampled memory costs are in results JSON for every case and batch. Pass-one total process CPU was 986.83 seconds; maximum sampled process peak was 498.0 MiB. CPU includes mandatory verification replay and audit; VM learning-to-solution costs exclude held-out work. No GPU/model/API calls were used. Resource caps and 180-second batch cancellation remained fixed. Detailed records distinguish all attempted candidates from installed discoveries.

## Per-function and per-seed primary outcomes

Numbers are evaluation counts to verified installed solution; parenthesized values classify construction. Unsolved rows are censored, not successes at 256.

| Seed | Function | Systematic | Novelty | Reuse | Semantic |
| ---: | --- | --- | --- | --- | --- |
| 56518 | AND | 95 (systematic) | censored ≥256 | censored ≥256 | censored ≥256 |
| 56518 | OR | censored ≥256 | censored ≥256 | censored ≥256 | censored ≥256 |
| 56518 | XOR | censored ≥256 | censored ≥256 | censored ≥256 | censored ≥256 |
| 56518 | XNOR | censored ≥256 | censored ≥256 | censored ≥256 | censored ≥256 |
| 57760 | AND | censored ≥256 | 215 (reorder) | 92 (recombination) | censored ≥256 |
| 57760 | OR | censored ≥256 | censored ≥256 | censored ≥256 | censored ≥256 |
| 57760 | XOR | censored ≥256 | censored ≥256 | censored ≥256 | censored ≥256 |
| 57760 | XNOR | censored ≥256 | censored ≥256 | censored ≥256 | 122 (substitution) |
| 50647 | AND | censored ≥256 | 228 (substitution) | censored ≥256 | censored ≥256 |
| 50647 | OR | censored ≥256 | censored ≥256 | censored ≥256 | censored ≥256 |
| 50647 | XOR | censored ≥256 | censored ≥256 | censored ≥256 | censored ≥256 |
| 50647 | XNOR | censored ≥256 | censored ≥256 | censored ≥256 | censored ≥256 |
| 15438 | AND | 77 (systematic) | censored ≥256 | censored ≥256 | 170 (substitution) |
| 15438 | OR | 137 (systematic) | 238 (substitution) | censored ≥256 | censored ≥256 |
| 15438 | XOR | censored ≥256 | censored ≥256 | censored ≥256 | censored ≥256 |
| 15438 | XNOR | censored ≥256 | censored ≥256 | censored ≥256 | censored ≥256 |
| 65200 | AND | censored ≥256 | censored ≥256 | censored ≥256 | 86 (substitution) |
| 65200 | OR | censored ≥256 | censored ≥256 | censored ≥256 | censored ≥256 |
| 65200 | XOR | censored ≥256 | censored ≥256 | censored ≥256 | censored ≥256 |
| 65200 | XNOR | censored ≥256 | censored ≥256 | censored ≥256 | censored ≥256 |
| 27158 | AND | 97 (systematic) | censored ≥256 | censored ≥256 | censored ≥256 |
| 27158 | OR | censored ≥256 | 223 (reorder) | censored ≥256 | 199 (reorder) |
| 27158 | XOR | censored ≥256 | censored ≥256 | censored ≥256 | censored ≥256 |
| 27158 | XNOR | censored ≥256 | censored ≥256 | censored ≥256 | censored ≥256 |
| 32968 | AND | 243 (systematic) | 102 (substitution) | censored ≥256 | 167 (reorder) |
| 32968 | OR | censored ≥256 | 55 (reorder) | censored ≥256 | censored ≥256 |
| 32968 | XOR | censored ≥256 | censored ≥256 | censored ≥256 | censored ≥256 |
| 32968 | XNOR | censored ≥256 | censored ≥256 | censored ≥256 | censored ≥256 |
| 3828 | AND | 157 (systematic) | 19 (reorder) | censored ≥256 | 198 (substitution) |
| 3828 | OR | censored ≥256 | censored ≥256 | censored ≥256 | censored ≥256 |
| 3828 | XOR | censored ≥256 | censored ≥256 | censored ≥256 | censored ≥256 |
| 3828 | XNOR | censored ≥256 | censored ≥256 | censored ≥256 | censored ≥256 |
| 19895 | AND | 204 (systematic) | 53 (restart) | censored ≥256 | 53 (restart) |
| 19895 | OR | censored ≥256 | censored ≥256 | censored ≥256 | censored ≥256 |
| 19895 | XOR | censored ≥256 | censored ≥256 | censored ≥256 | censored ≥256 |
| 19895 | XNOR | censored ≥256 | censored ≥256 | censored ≥256 | censored ≥256 |
| 40224 | AND | censored ≥256 | 66 (substitution) | 46 (recombination) | censored ≥256 |
| 40224 | OR | censored ≥256 | censored ≥256 | censored ≥256 | censored ≥256 |
| 40224 | XOR | censored ≥256 | censored ≥256 | censored ≥256 | censored ≥256 |
| 40224 | XNOR | censored ≥256 | censored ≥256 | censored ≥256 | censored ≥256 |
| 35153 | AND | 144 (systematic) | 215 (reorder) | censored ≥256 | 215 (reorder) |
| 35153 | OR | censored ≥256 | 80 (substitution) | censored ≥256 | 228 (recombination) |
| 35153 | XOR | censored ≥256 | censored ≥256 | censored ≥256 | 236 (recombination) |
| 35153 | XNOR | censored ≥256 | censored ≥256 | censored ≥256 | censored ≥256 |
| 10172 | AND | 70 (systematic) | 250 (substitution) | censored ≥256 | censored ≥256 |
| 10172 | OR | 92 (systematic) | censored ≥256 | censored ≥256 | censored ≥256 |
| 10172 | XOR | censored ≥256 | censored ≥256 | censored ≥256 | censored ≥256 |
| 10172 | XNOR | censored ≥256 | censored ≥256 | censored ≥256 | censored ≥256 |

## Scientific interpretation: Q1–Q6

Q1. Primary genuine functional recombination occurred in 4 runs, across 3 distinct fresh seeds and functions AND, OR, XOR. This meets the preregistered recurrence milestone within this fixed synthesis substrate. Controlled and secondary counts are reported separately (3 and 3); they do not enlarge the primary endpoint.

Q2. Retention and recombination change trajectories. In the common-random-source comparison, two-entry FIFO semantic search versus no memory had 3 retention-only solves and 4 no-memory-only solves; difference -2.1 percentage points. The paired interval above shows uncertainty. This estimates the implemented retention strategy's effect under shared indexed opportunities; it cannot force matching coverage or remove differing feedback/work. FIFO versus fitness/diversity had 2 versus 3 exclusive solves. These findings support only the tested conditions, not a blanket memory benefit.

Q3. An optimal archive size is not established: only zero/two were executed, and 4/8 remain blocked. Replacement effects are separated at capacity two.

Q4. No primary superiority over systematic search survives the preregistered aggregate paired inference. Candidate counts and virtual work must both be considered. Richer feedback remains a separate factor.

Q5. Cross-function genuine-composition milestone: PREDECLARED_MILESTONE_MET. Per-function and per-seed tables show its practical limits. Failures remain failures; no policies, seeds or budgets were repaired after freeze.

Q6. This establishes only the observed reliability within the current two-input Boolean grammar. It does not directly test arithmetic or a more complex algorithmic domain. Stabilize the verified substrate and design a separately preregistered, representation-checked arithmetic/compositional study before any architecture expansion. Meta-learning is NOT DEMONSTRATED: developers authored the search strategies. No Rust migration, long-term memory subsystem or new processor design was attempted.

## Reproduction

From the repository root, build with dotnet build Anam.sln -m:1 and run dotnet run --project tests/Anam.Tests --no-build. The batch CLI is dotnet run --project src/Anam.Cli --no-build -- --experiment 6f --phase primary --provider reference --seed 56518 --report results/fresh-006f-results.json. Use phase controlled or transfer and the corresponding frozen seeds. Report paths must be new. The scripts/run-experiment006f.cjs orchestrator runs each complete study twice, refuses existing output, enforces external timeout and verifies batch hashes; run it in a fresh checkout/output directory to avoid overwriting preserved results. Run primary and controlled before transfer; transfer requires the primary verification marker. scripts/analyze-experiment006f.cjs derives reports from detached evidence only and refuses overwrites. Freeze/manifest SHA-256s define the exact source/configuration. Original 006E remains independently executable using its prior CLI.
