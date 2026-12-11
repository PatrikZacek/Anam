# Experiment 006F preregistration — v1

Recorded 2026-11-05 before all confirmatory execution. Original 006E policies are preserved. This is replication, robustness and causal attribution, not new intelligence or a search-policy tuning exercise.

## Hypotheses

H1: functional recombination can recur on fresh seeds, beyond original XNOR 6108.
H2: retention capacity and replacement influence discovery; larger archives need not help.
H3: distinct observed behaviors may improve efficiency; extra feedback is a separate information factor.
H4: recombination may discover solutions missed by matched non-recombining search. Common indexed opportunities isolate draw consumption, not downstream trajectory effects.
H5: capability should recur across seeds and functions; isolated success is insufficient.
Meta-learning remains NOT DEMONSTRATED under every possible result.

## Engineering gate and preservation

Before new scientific evaluation: original solution builds without warnings; all 001–006E regression tests pass; 006E full command completes all 91 cases and fresh-machine replays. Its gzip SHA-256 is E5B041A43BF20C03F2B19F7210354ACE7438E01AF9C428674634FCF57E824CF0, identical to original evidence. All 183 manifest entries, 175 frozen sources and 28 earlier evidence artifacts were checked before changes. Required original successes: OR/49003/novelty/50, OR/17011/systematic/145, AND/6107/novelty/129, XNOR/6108/reuse/62. Whole-trace equality covers bytecode, parents, writes, trials, commits, held-out outputs, ablation and Core freeze. Original files are not repaired or rewritten. New tests validate counter draws including episode 256, no-feedback behavior, bounds, distinct behaviors, VM provenance, retained parents, isolation and fresh replay on synthetic projection mask 5, using seeds 1,12345,65535, excluded below.

## Feasibility and implementation limits

256 bytes per neuron, eight neurons, no host archive, same ISA. Author layout: frame 0..131; archive 132..163; unused 164..170 (new counter draw buffer); behavior response 171..182; lineage/structure 183..191; transaction descriptor 192..204; archive bookkeeping 205..208; initialization 209; unused semantic-policy cursor 210..212; tokens 213..215; episode 216..217; best/validity/score 218..220; unused 221..224; operator/legacy RNG 225..227; decoder 228..229 and 231..233; generated count 238..239; reserved rejection count 240..241; selected-cell pointer 247; commit flag 251; installed-best tokens 252..254. Other unused bytes: 230,234..237,242..246,248..250,255. This leaves 28 unassigned bytes, or 30 if reserved rejection counters are reclaimed, before counter-v1 uses seven. The 132-byte frame remains staged in full. Four descriptors need 64 bytes (32 extra); eight need 128 (96 extra). Four do not fit the unchanged allocation, though a carefully redesigned packed layout could potentially reclaim temporaries. Eight plus the frame alone need 260 bytes, before control/response/transaction state.

SimulationOptions rejects MemoryBytes>256. LDR/STR immediate addresses, LDI/STI address registers, CBEGIN and STAGE lengths are bytes. Merely increasing the array length is insufficient: wider/banked addressing and transaction/snapshot contracts would be needed. No such VM redesign is introduced. Expanded-capacity investigation (4/8) is BLOCKED in this implementation; results support only 0 versus 2 entries. No optimal-size conclusion is permitted. RAM remains identical for all executed comparisons. This limitation is declared before trials, not inferred from poor performance.

## Primary matrix and seed commitment

Primary masks: AND=8, OR=14, XOR=6, XNOR=9; row order 00,01,10,11. Original 006D analysis has verified representation with the actual VM. Identical canonical 149-cell vocabulary, three four-byte cells, source-aware communication, training {0,128} squared and held-out {1,127,129,255} squared. Full fresh start each case. Target labels are assigned only after the learner is frozen.

Four unchanged 006E strategies systematic, novelty, reuse, semantic, each with full condition, across four masks and twelve seeds = 192 primary cases (48 matched instances). D's schedule is not replaced. Primary streams preserve original sequential PRNG and its known policy-dependent consumption; causal claims use the separate controlled study.

Seed generation: UTF-8 SHA-256 of ANAM-006F-v1|domain|i, i starts at zero and increments without leading zeros; domain primary then secondary. Interpret digest bytes 0..1 as unsigned little-endian 16-bit integer. Reject zero, previous retained seeds and engineering/original seeds {1,12345,65535,6006,6007,6008,17011,49003,6106,6107,6108,6109}. Continue until twelve seeds per domain. No outcomes were consulted. This samples the legacy effective 16-bit seed space; it is not evidence of probabilistically independent PRNG draws.

Primary seeds: 56518, 57760, 50647, 15438, 65200, 27158, 32968, 3828, 19895, 40224, 35153, 10172.
Secondary seeds: 13040, 22439, 31882, 57749, 59387, 21292, 64918, 2105, 41136, 46894, 64663, 58725.
Commitment SHA-256 over compact JSON UTF-8 (without newline), property order PrimarySeeds then SecondarySeeds: B315161B42CB95FA928278AD49299507720AB68133A97D6A2A049C1E20363441.

## Separate controlled and retention study

Same 48 primary task/seed instances, eight configurations = 384 main cases:
counter-v1 novelty/full, reuse/full, semantic/full, semantic/no-memory, semantic/no-recombination, semantic/no-novelty, semantic/aggregate-only, semantic/full with fitness-diversity-v1. All except the last retain original FIFO rules and schedules. No-memory and aggregate-only are zero-archive controls; comparing full semantic FIFO to fitness-diversity isolates replacement at capacity two. No novelty retains valid FIFO history regardless of observed behavior. Additional RAM and richer feedback are reported independently of outcome.

Counter-v1 mapping: w=(seed + episode*0x9E37 + slot*0x7F4B + domain*0xB529) modulo 65536; draw=((low(w)+high(w)) modulo 256) modulo 149. Domain=1, episode=1..256, slots 0..6. All arithmetic executes as ordinary byte VM instructions. Unrolled counter-bit additions compute the indexed word directly, not from prior draw consumption. Seven slots are computed each episode even when unused: restart tokens 0,1,2; base parent 3; selected cell 4; donor 5; substitution 6. Parent/cell choices reduce their assigned draw modulo occupancy/3. Bias and correlations in this simple source are acknowledged; no cryptographic or unbiased claim. The host checks this formula after execution and never selects candidates. Compare first candidate divergence, overlap, coverage and reserved draw counts. Same inputs cannot force matching candidates once archives diverge.

Fitness-diversity-v1: admit only valid candidates with available response. Reject any behavior already present (all eight output/readiness bytes), preserving its earlier representative. Fill empty slots in FIFO order. When full, select the lower exposed-fitness slot, breaking ties by lower slot index; admit only if the new exposed fitness strictly exceeds that minimum. Otherwise retain the archive. This lexicographic distinctness/fitness rule is generic and uses no labels/witnesses. An equal-fitness novel candidate may fill an empty slot but cannot evict a full archive; this deliberate exploitation bias may hurt. The globally best installed program remains independent and uses unchanged strict-improvement CCOMMIT.

## Secondary study

After primary integrity and independent reproduction pass: original four policies, independent secondary seeds, masks NAND=7, NOR=1, implication x→y=11, reverse implication=13 =192 secondary cases. Fresh starts only; no carryover condition. These are new Boolean behaviors within the same grammar, not a new algorithmic domain. Targets are committed now; no grammar changes or easier substitutions after outcomes. Any representation limitation must be reported. No target-specific learner is added.

## Gates, resources and causal controls

256 evaluated candidates, including invalids and duplicates. Early stop only at installed 4/4 training solution. Require bounded VM execution, 16/16 held-out, commit, twelve VM byte-write sites, exact parent-fragment bytes, trial isolation, no Core edits, exact replay and computational ablation degradation. Genuine recombination additionally needs distinct valid parent IDs present in the archive before construction, child behavior different from both, and the full functional gate. Restart solutions are never credited to memory. Every successful recombination gets fresh no-code/no-structure/no-feedback/teacher-only control runs with that same policy, seed, target and resource contract, plus restoring its donated cell to the base parent's cell and scoring that independent ablation. These extra controls are excluded from primary/factorial sample sizes.

CPU only, 8×256 RAM, 4096 program bytes/neuron, 8192 live activation instructions, 4096 trial/replay instructions, 128 trial events, 32 pending events, 16 synapses, 100000 live audit records, trial snapshot budget 262144 logical bytes. Sample working set every 16 episodes and after each case at 512 MiB. Each batch is one seed/study, bounded 180-second cancellation, plus external 200-second process timeout. Stream complete cases to gzip and release them; no multi-case snapshot retention. Timing/working sets are outside deterministic traces. First engineering failure stops all further scientific batches; no seed replacement, budget increase or policy repair after freeze. Incomplete evidence is retained and labeled ENGINEERING_STOP. No models, GPU, paid API, power or driver changes.

## Replay, metrics and analysis

Every case independently reruns from a fresh VM and compares full deterministic serialized evidence. Run every study a second time in separate processes, compare each batch gzip SHA-256, then concatenate deterministic gzip members into the complete trace artifact. Gzip timestamps must remain deterministic. Freeze source/project/CLI/test files plus this preregistration and seed artifact before execution. Preserve original 006E evidence and source byte representations in its Git base; additive integration is recorded separately.

Trace: candidate bytes/hash, author, construction offsets, operator, parent/donor/cell, trial observed behavior/readiness/validity/fitness, archive before/after, novelty, commits, VM work, initial/final snapshots, exact replay and held-out outputs. Analyze occupancy, evictions, retained behavior count, equal-fitness distinct behaviors, repeated parents, self-donation, improvement over base parent and genuine functional composition. Global novelty is distinct from difference from both parents. All attempted recombinations, invalids and self-donations stay in denominators. Report novel behaviors/100 evaluations, globally novel executable recombinations/attempts, verified correct recombinations/attempts, behaviors and discoveries per retained archive byte (null for zero), and physical RAM/code costs. Unsolved time-to-solution is null/right-censored at 256, never a successful time of 256. Conditional solved-run means are descriptive and selection-biased.

Primary paired comparisons: six unordered policy pairs. Report solved proportions/differences and per-function exact two-sided McNemar binomial tests on discordant seeds, Holm adjustment across 24 tests. Aggregate 95% percentile bootstrap intervals for difference in success proportion resample the twelve seed clusters (all four functions together), 10000 resamples with fixed analysis PRNG seed 006F, no seed selection. Aggregate exact paired permutation tests enumerate all 4096 swaps of each seed's four-task policy vectors; Holm adjustment across six comparisons. Report VM work separately. Cross-function robustness means genuine composition observed on at least two function families and at least two distinct fresh seeds; replication milestone means at least two distinct fresh primary seeds. Controlled/secondary findings remain separate and exploratory with respect to primary superiority. No statistically inconclusive comparison supports general superiority.

Report ENGINEERING_VALIDITY, FUNCTIONAL_RECOMBINATION_REPLICATION, COMPARATIVE_SEARCH_ADVANTAGE, CROSS_FUNCTION_ROBUSTNESS and META_LEARNING independently. Answer Q1–Q6 from executed evidence and acknowledge every blocked stage. No single overall scientific PASS.
