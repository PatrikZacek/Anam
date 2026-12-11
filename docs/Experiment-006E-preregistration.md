# Experiment 006E preregistration — v1

Frozen 2026-11-05 before executing the 006E public OR comparison. Engineering tests exercise label isolation and VM mechanics using synthetic labels and mask 5, with reward disabled for the semantic runs. They do not select policies by OR performance. Existing 006D evidence and private witnesses are not initialization data. Source hashes in `Experiment-006E-freeze.json` fix this implementation before the first public run.

## Fixed hypotheses and information contract

Compare whether bounded retention of observed candidate behavior and fragment reuse improves discovery at 256 evaluations. No consciousness, general intelligence, new search-strategy invention or meta-learning claim is tested. Development authored the policies.

Circuit-limit contract 3 opts into behavior-response version 1. No opcode or candidate grammar changes. CTRIAL writes to author RAM 171..182: version, count, four interleaved output/readiness pairs, then little-endian exact trial instruction count. General engine capacity is configurable 1..16 public cases; a response is unavailable (all zeros) on invalid trial, excess capacity or unrepresentable 16-bit cost. Missing outputs are canonicalized to zero plus readiness=0. CBEGIN and every CTRIAL clear the response, including stale/consumed trials. The default contracts preserve existing behavior.

The response reads actual replay-verified VM outputs, never ExpectedOutput or Correct. Aggregate score remains separate and can be disabled. No fine-grained correctness condition is run. Aggregate scores across multiple informative queries can themselves constrain target labels; this experiment does not claim information-theoretic secrecy against such inference. Held-out outputs and private witnesses never return to the learner.

## Fixed policies and memory

A `systematic`: byte-identical 006D systematic compiler, same canonical order and seed mapping, aggregate feedback only.

B `novelty`: three-token candidates with two-entry distinct-behavior archive; cycle independent restart, single canonical-cell substitution, swap first two cells, single substitution.

C `reuse`: same archive; cycle restart and three one-cell recombinations. No substitution/reordering. Recombination chooses a base parent, a cell index and a donor from retained candidates. Self-donation is allowed and counted as a tested recombination, not presumed novelty.

D `semantic`: same archive; cycle restart, substitution, swap first two cells, recombination. This exploration continues on plateaus and does not require local fitness improvement. It is a fixed cycle, not an adaptive plateau detector. Cell substitution can alter opcode or operands; there is no separate operand-only operator in 006E.

Each archive entry is exactly 16 bytes: three canonical tokens, eight output/readiness bytes, aggregate score, 16-bit evaluation ID, 16-bit trial cost. Presence implies execution validity. Capacity is exactly two entries / 32 bytes at RAM 132..163. Entries reference complete detached provenance by ID; no host archive is consulted. Duplicate behavior preserves the earlier representative regardless of fitness/cost. New behavior is inserted FIFO, including lower-than-global fitness, replacing oldest at capacity. Two candidates of equal score with different observed behavior can coexist. Costs are retained for inspection, not used to select parents. Full histories are host audit evidence only.

VM compares token identities against the archive and stores structural novelty at RAM 191 and token Hamming distance to the selected parent slot at RAM 190 (only meaningful when a parent exists). Behavioral novelty is checked separately using all eight observation bytes. Parent selection is uniform only with respect to the bounded projected pseudorandom draw; no unbiased-distribution claim is made.

PRNG: 16-bit Weyl recurrence +0x9E37; token draw is the wrapping byte sum of high/low state bytes modulo 149. Selection reduces the same draw modulo archive count. No private rankings or witness programs determine order. Best installed code is protected separately: only a valid strict aggregate improvement is committed through CCOMMIT; others CABORT. No host code selects or supplies a candidate.

Additional RAM: response 12 bytes; lineage/structural diagnostics 183..191 (9); archive count/replacement/scan 205..208 (4). Other RAM follows the 006D frame, descriptor, counters, decoder and best-token fields, within existing 256 bytes. Total physical allocation remains eight neurons × 256 RAM bytes; program capacity remains 4096 bytes per neuron. Actual compiled lengths are measured. No resource expansion beyond versioned feedback/audit and the existing 256-attempt cap.

## Fixed benchmark and controls

Public seeds: 6006, 17011, 49003. A CLI base seed other than 6006 defines a separate reproduction variant, not the primary comparison. Public OR training is {0,128} squared, predicates >127, output 0/1. Held-out raw inputs are {1,127,129,255} squared. All four Boolean combinations are public; this tests new raw values, not unseen Boolean rows.

Run A/B/C/D full plus D no-memory, no-recombination, no-novelty, no-mutation, aggregate-only, no-code, no-structure, no-feedback and teacher-only. No-novelty retains every valid candidate FIFO. No-memory retains none but receives the same behavioral observations. Aggregate-only has the same empty-archive restart stream without the observation response; this provides an information-access comparison. No-mutation follows C's operator schedule. No-code/no-structure retain VM permission enforcement. Teacher-only never activates autonomous search. No-feedback exposes validity/outputs/cost but zero aggregate score. Independent conventional 006D traversal runs in separate analysis machines for each seed.

Maximum 256 evaluated candidates and 256 episodes per run, one candidate per active episode. Stop early only on a successfully installed 4/4 program. No duplicate retries. Invalid candidates count against the budget. Zero evaluations in the scaffold control is intentional. No larger-budget secondary experiment is authorized by this preregistration.

CPU only, eight neurons, 8192 instructions/live activation, 4096 total trial/replay instructions, 128 trial events, existing circuit isolation, code/queue/snapshot limits, cancellation, 180-second whole-command timeout, sampled 512 MiB process working-set ceiling. Limits are application checks, not OS quotas. The longer orchestration timeout accommodates more controls and mandatory exact replay; candidate and VM budgets do not increase. No local model, GPU, API credentials or post-freeze Core calls.

## Gates and conditional sealed evaluation

Engineering tests must pass before public execution: legacy regressions, label-independent observations, exact output/cost correspondence, overflow and opt-out, version/range rejection, two-entry bounds, distinct behaviors at equal fitness, no-reward rollback, 12 actual VM construction byte-write sites, canonical provenance and exact replay. Independent 006D analysis must confirm intended families remain representable. Its exported contract contains flags/counts/hashes, not witness bytecode.

Every public case is rerun from fresh initialization and its complete deterministic evidence compared before acceptance; timing is excluded. A public scientific PASS requires at least one B/C/D full seed with valid VM-generated and installed novel composition, 4/4 training, 16/16 held-out, at least two executable structures observed, degradation under neutral-cell ablation, zero live VM faults, no post-freeze Core edits, unchanged evaluation code/topology, verified fragment provenance and exact replay. A systematic-only solution is reported but does not unlock the semantic hypothesis gate. 12/16 never passes.

Only after that gate and representation verification, freeze all sealed learners, then assign AND/OR/XOR/XNOR in a deterministic shuffle seeded by base seed XOR 0x006e. Seeds base+100 through base+103, same policies/controls/grammar, no carryover learned state. Compare each family with its matched systematic and conventional baseline. Report every case; an aggregate sealed PASS means at least one exact new-family B/C/D solution, not universal transfer. Report OR separately. A failed public gate generates zero sealed tasks. No public algorithm, budget, seed or criterion changes after seeing results.

## Fixed evidence and analysis

Record complete candidate bytes, SHA-256, author, actual indirect-write instruction offsets, CBEGIN site, parent/donor IDs, selected cell, operation, author RAM, signature, validity, real/exposed aggregate score, costs, commit decision and resulting installed program hash. Audit all live indirect writes under contract-3 opt-in; fork writes are not added to legacy trial traces. Stream complete cases to gzip JSON. Compare full-run compressed replay separately and publish source/config/evidence SHA-256 manifests. Preserve all earlier evidence hashes.

Report raw/evaluated/unique bytecode counts, unique executable programs and structures, behavior count, invalid/duplicate/semantic-duplicate counts, improvement indices, best history, recombination counts including invalid and self-donation, commits/links/recruitment, VM/trial instructions/events, archive utilization, RAM/code cost, CPU/working set, held-out rows, episodes and zero teacher interactions.

Novelty yield = 100 × globally first-seen valid signatures / evaluated attempts. Semantic duplicates = executable attempts minus distinct signatures. Composition success = globally novel executable recombinations / all recombination attempts; report null when denominator is zero. Also count children different from both parents without confusing this with globally novel behavior. Improvement indices and their differences give evaluations per best-score gain. Time-to-solution is null for failure, never 256 represented as a successful time. Report evaluation and VM-work costs separately; CPU measurements include verification replays and are not directly comparable with abstract VM instruction counts.

Interpret gains using no-memory/no-novelty/no-recombination/no-mutation and aggregate-only controls. More observations and more VM work must not be described as free learning gains. Three deterministic seeds do not support broad statistical claims. A failure remains a scientific failure, with no repair after outcomes.
