# ANAM — Experiment 006E: Semantic-guided program synthesis

Date: 2026-11-05. Branch: experiment/006e-semantic-synthesis, based on the existing dirty experiment/006d-search-policy checkout. Earlier work was retained; affected shared-source files were backed up and verified before applying narrow changes. No prior evidence was rewritten.

**Public gate: PASS. Conditional sealed gate: PASS, with limited transfer.** A behavior-retaining VM policy solved public OR after 50 evaluations. Fragment reuse solved sealed XNOR after 62 evaluations. AND was also solved, but its successful candidate arose from a restart. XOR and the primary policies' sealed OR case failed. These are discoveries of programs by development-authored search policies, not discovery of a new search strategy or evidence of meta-learning.

## Implementation and information access

006E-A adds opt-in circuit-limit contract 3 / behavior response v1 without a new ISA opcode. Candidate vocabulary remains the same 149 canonical four-byte cells and three editable cells (3,307,949 byte-distinct programs). Independent 006D analysis again verifies AND/OR/XOR/XNOR through actual VM execution, exposing only proof flags, counts and hashes. No private witness bytes enter candidate generation, initialization, selection or prompts.

CTRIAL writes a bounded 12-byte response at author RAM 171..182: version/count, four output/readiness pairs and exact 16-bit trial work. Outputs come from replay-verified sandbox execution. Expected outputs and per-row correctness do not enter this response. Aggregate reward remains separate; no-feedback disables reward while preserving observations. Missing output is not confused with output zero. Invalid/overflow/unavailable responses are cleared. Default legacy configurations remain opt-out. This trusted-process data-flow boundary is not an OS security sandbox. Aggregate rewards can constrain labels over multiple queries; no information-theoretic secrecy claim is made.

006E-B stores two descriptors in 32 bytes of neuron RAM, including canonical bytecode identity, behavior, score, cost and evaluation IDs. Only valid candidates enter; IDs link to full audit lineage. Exact duplicate behavior keeps its earlier representative. New behavior replaces the oldest entry FIFO, even at lower fitness than the installed best. A separate VM structural comparison records token Hamming distance and byte novelty. The read-only postrun analysis measures equal-fitness distinct-behavior retention, below-best entries and archive turnover. Host histories are evidence and never consulted by the learner.

006E-C constructs every candidate using neuron instructions. Policies cycle restart, substitution, reorder and/or one-cell recombination, with the precise schedules fixed in preregistration. Parents and donor cells are chosen inside the VM. Best code is published only by a valid strict-improvement CCOMMIT; exploration never replaces it. Plateaus do not stop exploration, but there is no adaptive plateau detector. Cost is retained rather than optimized. Operand-only mutation is not a separate 006E operator.

The full RAM allocation stays 256 bytes per neuron; eight neurons stay allocated. The archive adds 32 used bytes, its response 12, lineage/structural diagnostics 9 and archive bookkeeping 4. Code lengths are A 1874, B 3033, C 3007, D 3110 bytes (4096-byte limit). Disabled-memory cases reserve the same physical RAM but have zero occupied archive entries. Trial limits stay 4096 instructions/128 events; live activation limit stays 8192. No Core interaction occurs after freeze; no GPU, local model or paid API was used.

## Public comparison

All cases used the frozen 256-candidate ceiling, identical training/held-out inputs and the same grammar. Success stops evaluation early; unsolved runs use all 256. Systematic and novelty each solved one of three seeds, on different seeds; reuse and full semantic solved none. Comparing 50 with 145 across different seeds alone would not establish a general speedup.

| Seed | Policy | Evaluated / unique | Valid | Behaviors | Best /4 | Held-out /16 | VM instructions |
| --- | --- | --- | --- | --- | --- | --- | --- |
| 6006 | systematic | 256 / 256 | 218 | 17 | 3 | 12 | 357845 |
| 6006 | novelty | 256 / 224 | 239 | 14 | 3 | 12 | 404102 |
| 6006 | reuse | 256 / 121 | 256 | 14 | 3 | 12 | 379986 |
| 6006 | semantic | 256 / 176 | 246 | 20 | 3 | 12 | 389573 |
| 17011 | systematic | 145 / 145 | 125 | 15 | 4 | 16 | 197172 |
| 17011 | novelty | 256 / 218 | 244 | 13 | 3 | 12 | 385389 |
| 17011 | reuse | 256 / 121 | 255 | 16 | 3 | 12 | 378107 |
| 17011 | semantic | 256 / 178 | 244 | 12 | 3 | 12 | 395494 |
| 49003 | systematic | 256 / 256 | 215 | 17 | 3 | 12 | 365682 |
| 49003 | novelty | 50 / 45 | 50 | 11 | 4 | 16 | 68371 |
| 49003 | reuse | 256 / 116 | 241 | 13 | 3 | 12 | 424910 |
| 49003 | semantic | 256 / 180 | 249 | 23 | 3 | 12 | 375565 |

The conventional isolated host traversal exactly matches systematic candidate counts, valid counts, behavior counts, trial work and outcomes: public seed 17011 passes after 145 attempts; the other two fail at 256. It supplies no candidates to learner machines. Host-generation CPU work is not equivalent to virtual ISA instructions.

At public seed 49003, B succeeds within 50 evaluations/68,371 total VM instructions while the same-seed systematic baseline fails within 256/365,682 total VM instructions. Both totals include held-out work; B uses 67,315 instructions for learning alone. This is a case-specific improvement at both evaluation and VM-work budgets. It does not improve the three-seed public success proportion over systematic (both 1/3).

## Sealed transfer

Only after the public gate, representation and per-case replay checks passed were four frozen task instances assigned. Each table cell gives held-out correctness and evaluated candidates in parentheses. All perfect solutions scored 4/4 training, installed through the VM and passed causal ablation and replay.

| Family / seed | Systematic | Novelty | Reuse | Full semantic |
| --- | --- | --- | --- | --- |
| XOR / 6106 | 12/16 (256) | 12/16 (256) | 12/16 (256) | 12/16 (256) |
| AND / 6107 | 12/16 (256) | 16/16 (129) | 12/16 (256) | 16/16 (129) |
| XNOR / 6108 | 8/16 (256) | 12/16 (256) | 16/16 (62) | 12/16 (256) |
| OR / 6109 | 12/16 (256) | 12/16 (256) | 12/16 (256) | 12/16 (256) |

Semantic policies solved two of the three new-family instances (AND and XNOR) across policies, with one seed per family. No single semantic policy solved both. XOR failed throughout the primary comparison. The AND success was generated by a restart, so it is not direct evidence of a useful retained fragment. The XNOR success was generated by genuine fragment recombination.

## Successful program origins and causal checks

These bytes are post-run observations, not preloaded witnesses. The full hashes, construction offsets, parent IDs and resulting program hashes are in postrun-analysis JSON and the compressed traces.

| Phase / family / seed | Policy | Evaluation / origin | Cells (12-byte hex) | Held-out → ablated | Learning VM instructions |
| --- | --- | --- | --- | --- | --- |
| public / OR / 17011 | systematic | 145 / systematic | 040003000601030106020001 | 16 → 4 | 196132 |
| public / OR / 49003 | novelty | 50 / substitution | 060000010302000004020100 | 16 → 4 | 67315 |
| sealed / AND / 6107 | novelty | 129 / restart | 060203010600000203020000 | 16 → 12 | 179572 |
| sealed / AND / 6107 | semantic | 129 / restart | 060203010600000203020000 | 16 → 12 | 182262 |
| sealed / XNOR / 6108 | reuse | 62 / recombination | 0501000007037A0006020301 | 16 → 8 | 101521 |

The decisive XNOR composition combined parent candidate 41 and donor 61, replacing zero-based cell 2:

| Role | Cell bytes | Observed outputs |
| --- | --- | --- |
| Parent | 0501000007037A0006030100 | 0,0,0,0 |
| Donor | 0403010007017A0006020301 | 0,1,0,1 |
| Child 62 | 0501000007037A0006020301 | 1,0,0,1 |

The child was valid, globally behaviorally novel, different from both parents, scored 4/4, was committed, and achieved 16/16 held-out. Neutral-cell ablation reduced it to 8/16. Its SHA-256 is 37D0F613C1448650219F06BB62060D39CFB2A9B0D878D3ED5C0B19DC7A8D4522. Every child byte is checked against the retained base parent plus the recorded four-byte donor fragment. Self-donation and unsuccessful compositions remain in the denominators.

## Controls and attribution

| D condition | Public 6006 | Public 17011 | Public 49003 | XOR 6106 | AND 6107 | XNOR 6108 | OR 6109 |
| --- | --- | --- | --- | --- | --- | --- | --- |
| full | 12/16 (256) | 12/16 (256) | 12/16 (256) | 12/16 (256) | 16/16 (129) | 12/16 (256) | 12/16 (256) |
| no-memory | 12/16 (256) | 12/16 (256) | 12/16 (256) | 12/16 (256) | 12/16 (256) | 8/16 (256) | 16/16 (156) |
| no-recombination | 12/16 (256) | 12/16 (256) | 16/16 (50) | 12/16 (256) | 16/16 (129) | 12/16 (256) | 12/16 (256) |
| no-novelty | 12/16 (256) | 12/16 (256) | 16/16 (75) | 12/16 (256) | 16/16 (129) | 12/16 (256) | 12/16 (256) |
| no-mutation | 12/16 (256) | 12/16 (256) | 12/16 (256) | 12/16 (256) | 12/16 (256) | 16/16 (62) | 12/16 (256) |
| aggregate-only | 12/16 (256) | 12/16 (256) | 12/16 (256) | 12/16 (256) | 12/16 (256) | 8/16 (256) | 16/16 (156) |
| no-code | 0/16 (256) | 0/16 (256) | 0/16 (256) | 0/16 (256) | 0/16 (256) | 0/16 (256) | 0/16 (256) |
| no-structure | 0/16 (256) | 0/16 (256) | 0/16 (256) | 0/16 (256) | 0/16 (256) | 0/16 (256) | 0/16 (256) |
| no-feedback | 0/16 (256) | 0/16 (256) | 0/16 (256) | 0/16 (256) | 0/16 (256) | 0/16 (256) | 0/16 (256) |
| teacher-only | 0/16 (0) | 0/16 (0) | 0/16 (0) | 0/16 (0) | 0/16 (0) | 0/16 (0) | 0/16 (0) |

The public OR improvement is consistent with useful retained candidate history, but does not isolate semantic novelty as the sole cause. Removing memory fails on seed 49003; removing novelty still solves it after 75 evaluations; removing recombination solves it after 50 while full D fails. More mechanisms were not uniformly better. The no-novelty control retains ordinary valid FIFO history, so some gain is compatible with generic fragment history and changed search coverage.

The sealed XNOR reuse result provides direct evidence that fragments can combine into a new correct function. No-mutation duplicates that success, whereas full D and no-recombination fail. This supports a benefit of the reuse-heavy schedule on this one case. Operator changes also alter random-draw consumption and search trajectories, so this is not a clean estimate of a universal causal effect size.

The AND solution occurs on a restart in both B and D; no-novelty and no-recombination also solve it at the same evaluation. It cannot be credited to a novel compositional step. Conversely, the sealed OR case is solved only by no-memory and aggregate-only restarts (156 evaluations), while all primary semantic policies fail. Retention can hurt exploration under a small archive and this schedule.

All seven no-memory versus aggregate-only pairs have identical candidate streams: true. Merely making unused observations available does not explain their outcomes. A/B/C/D differ in both information access and VM/storage work; richer feedback is never treated as free. No-code/no-structure/no-feedback/scaffold controls all achieve 0/16 with no installed usable receiver. Here zero includes missing output, not necessarily an all-zero classifier.

Coverage and duplication do not explain a uniform advantage: systematic has no byte duplicates; reuse has substantial structural duplication. D sometimes observes more behavior (23 versus B's 11 on public 49003) yet fails while B succeeds. No observed perfect-training candidate is discarded by global selection; every such candidate is installed. Aggregate-only reward therefore did not lose an already-evaluated solution.

## Composition and efficiency measurements

| Phase / seed | Policy | Executable / recombinations | Globally novel / attempts | Different from both parents | Novelty /100 evaluations |
| --- | --- | --- | --- | --- | --- |
| public / 6006 | reuse | 192 / 192 | 7 / 192 | 18 | 5.47 |
| public / 6006 | semantic | 64 / 64 | 1 / 64 | 2 | 7.81 |
| public / 17011 | reuse | 192 / 192 | 7 / 192 | 16 | 6.25 |
| public / 17011 | semantic | 64 / 64 | 0 / 64 | 3 | 4.69 |
| public / 49003 | reuse | 192 / 192 | 1 / 192 | 5 | 5.08 |
| public / 49003 | semantic | 64 / 64 | 2 / 64 | 11 | 8.98 |
| sealed / 6106 | reuse | 192 / 192 | 3 / 192 | 9 | 5.08 |
| sealed / 6106 | semantic | 64 / 64 | 3 / 64 | 10 | 7.81 |
| sealed / 6107 | reuse | 192 / 192 | 2 / 192 | 7 | 3.91 |
| sealed / 6107 | semantic | 32 / 32 | 0 / 32 | 3 | 8.53 |
| sealed / 6108 | reuse | 46 / 46 | 2 / 46 | 3 | 9.68 |
| sealed / 6108 | semantic | 64 / 64 | 0 / 64 | 4 | 7.03 |
| sealed / 6109 | reuse | 192 / 192 | 5 / 192 | 10 | 5.08 |
| sealed / 6109 | semantic | 64 / 64 | 1 / 64 | 5 | 5.86 |

Across primary full policies, 34/1614 tested recombinations introduce a globally new executable behavior. Difference from both parents is weaker than global novelty and is separately counted. Semantically duplicate bytecode is not counted as a discovery. Zero recombination denominators report null rates, not zero success evidence. Novelty yield uses all evaluated attempts, including invalid ones. Failed time-to-solution is null.

Complete results contain raw/generated/evaluated counts, unique bytecode and executable structures, invalid and duplicate counts, fitness/best histories, trial instructions/events, commits, links, recruitment, memory occupancy, CPU and held-out rows. Postrun analysis adds explicit evaluations-between-improvements and stream identities. Summary VM totals include held-out work; VmInstructionsToSolution includes only learning activations, with trials charged. CPU includes each mandatory verification replay and analysis, so it must not be substituted for single-run learning work.

The full command consumed 79703.125 ms process CPU and peaked at 347054080 bytes (331.0 MiB). It completed within the frozen 180-second command deadline and sampled 512-MiB limit. These are application checks, not OS hard quotas. There are 91 learner cases and seven conventional baselines, with 91 additional fresh-machine case replays. Two entire command executions were performed for evidence reproduction; these are repeated observations, not extra experimental seeds or larger search budgets.

## Reproducibility and preservation

Build succeeded with zero warnings/errors. The complete existing test executable passes, including 001–006D plus new feedback isolation, overflow/opt-out, version/range validation, exact cost/output, bounded archive, equal-fitness behavior retention, no-reward protection, construction-site, fragment-provenance and deterministic-replay checks. Engineering tests ran before the frozen public comparison. Stages A/B/C were validated through those tests; CLI a/b/c perform representation/integrity checks only, while d/all run the registered comparison.

All 91 case replays match exactly. Every evaluated candidate has 12 actual neuron-authored computation-byte write offsets, author ID 3 and full hash/provenance records. Every executed trial preserves live circuit state. Independent full reruns produce identical gzip bytes, SHA-256 E5B041A43BF20C03F2B19F7210354ACE7438E01AF9C428674634FCF57E824CF0, size 23371250 bytes. Timing measurements are deliberately outside deterministic traces.

All 175 frozen source/project hashes still match. All 28 prior documentation/evidence files match their pre-work SHA-256 hashes. The manifest covers frozen sources, configuration, final report, results, traces and postrun analysis; it excludes itself to avoid a circular hash. Earlier experiment evidence remains untouched. Shared Engine/CLI/test integration changes are opt-in or additive. No commit was made over the user's pre-existing uncommitted work.

From D:/02_DEV/GIT/Anam, use fresh report paths because 006E refuses to overwrite evidence:

~~~powershell
dotnet build Anam.sln -m:1
dotnet run --project tests/Anam.Tests --no-build
dotnet run --project src/Anam.Cli --no-build -- --experiment 6e --phase all --provider reference --seed 6006 --report results/reproduce-006e-results.json
Get-FileHash docs/Experiment-006E-traces.json.gz
Get-FileHash results/reproduce-006e-traces.json.gz
~~~

## Scientific conclusion and limits

Maintaining candidate history inside the VM can guide useful synthesis in individual bounded cases. Public OR was found by substituting into a retained candidate, and sealed XNOR was constructed from two earlier fragments with a new behavior. These satisfy the computational synthesis gates. The evidence does not establish general superiority of semantic guidance: public success is tied with systematic, full D fails all public seeds, restart-generated solutions account for AND, and memory hurts sealed OR.

The likely limitations are the two-entry FIFO archive, frequent self/neutral recombination, fixed schedules, seed-sensitive coverage and destruction of useful intermediate register state. Representation is independently adequate; exact training signatures distinguish observed behavior; global best selection did not reject a solution. This experiment does not separately vary archive capacity, so memory capacity is a hypothesis rather than a demonstrated bottleneck. Additional resource use, feedback access and random-stream changes confound broad efficiency attribution. Three public seeds and one seed per sealed family are exploratory, not strong statistical evidence.

All four Boolean input combinations appear in training. Held-out transfer concerns raw values, and sealed tasks concern function families under the same communication scaffold. Structural adaptation remains two prescribed links, not discovered topology; there is no neuron recruitment or necessity proof for distributed computation. The fixed development-authored learner did not invent its own search algorithm. No consciousness, general intelligence or meta-learning claim follows.
