# Experiment 006D preregistration

Date: 2026-11-05. New experiment; all original 006C evidence is immutable.

Stage 0: independently replay all 16 held-out seed-6008 stimuli from the saved trace using its saved program. Compare exact activation tick/actor/input/instruction/fault projections and final receiver RAM; compare stateful and fresh execution against an independently calculated OR oracle. Stop progression if inconsistent.

Subsequent search-policy/coverage/budget specifications will be appended before any new search-strategy execution. No source/reference solution from space analysis will be supplied to a learner. All work is CPU-only, cancellable and bounded; no new ISA opcode is planned.

## Locked design before program-space reference discovery and strategy execution

Integrity gate passed: copy-left is correctly 12/16 for the balanced four input patterns. Original records remain untouched.

A: canonical vocabulary in the original palette order is NOP(1), MOV(16), ADD(16), SUB(16), GT(64), CONST(16), JZ(16), JMP(4): 149 byte-distinct cells, 149^3 programs. Analyze static control flow over this finite space. Analyze all straight-line compositions through depth three by merging identical full register states over all four binary inputs; validate any discovered Boolean-family witness in the real VM. Only representability booleans, counts and witness hashes leave analysis; witness bytes never enter learners. This is not a complete semantic census of branching programs.

Systematic strategy: canonical base-149 cursor, with triangular bijection:
token0 = (digit0 + seedOffset0) mod 149;
token1 = (digit1 + 37*digit0 + seedOffset1) mod 149;
token2 = (digit2 + 73*digit0 + 19*digit1 + seedOffset2) mod 149.
Offsets are the base-149 digits of the seed. The VM advances this cursor; no host-generated candidate stream is supplied. This is a bijection of all 149^3 byte-distinct programs, with deterministic resumable RAM state.

Diversity strategy: four retained three-token genomes and scores, round-robin exploration branches, exact 16-genome recent-history ring, and up to four local duplicate retries per episode. A 16-bit Weyl recurrence adds 0x9E37 modulo 65536 (period 65536 draws). Mutation modes cycle through instruction replacement, same-operation operand cycling, two instruction swaps, two-cell replacement, branch replacement, independent restart, and cross-bank fragment reuse. Each branch sees all modes. Bank retention allows neutral or better local scores, even below the global best. Global installation still requires strict improvement. No task-specific opcode order or target expression is supplied.

VM RAM tracks generation count, episode count/exhaustion, cursor, random state, exact recent genomes, bank scores/fragments, last validity/score and best genome/score. Actual trial execution cost and semantic behavior are measured by read-only audit analysis; they are not new feedback channels or new ISA instructions.

Budget: 256 episodes and at most 256 trials per new-policy seed; at most four duplicate retries per mutation episode. Version-2 opt-in circuit limits allow 256 attempts; version-1 cap remains unchanged. Existing eight units, 4096 code bytes, 256 RAM bytes, 8192 instructions/live activation, 4096 total trial/replay instructions, 128 trial events and other 006 bounds remain. Entire command: 60-second deadline, below-normal priority, 512 MiB sampled working-set ceiling. Complete case traces stream to gzip and are released between cases. No unbounded training.

Public seeds: 6006,6007,6008 (or explicit CLI seed plus 0/1/2). Public OR training {0,128} squared; held-out {1,127,129,255} squared. Score remains 0..4. No scoring changes. Compare original 006C generator (retaining its 64-episode self-limit), systematic, diversity, systematic no-code/no-structure/no-feedback, initial scaffold, and independent conventional systematic baseline. Report new strategies' matched 64-episode prefixes separately from their full budgets.

Public success requires one new-policy seed with 4/4 training, 16/16 held-out, at least two distinct executable structures, a new program absent from initial code/library, VM commit provenance, no post-freeze Core changes, unchanged code/topology during held-out evaluation, and neutral-cell ablation degradation. Systematic evaluated candidates must be 100% byte-unique; diversity must be at least 75% byte-unique. Otherwise public FAIL; do not generate sealed tasks.

Only after public success and independently verified representation of all intended families: initialize/freeze sealed learners before assigning AND/OR/XOR/XNOR masks in deterministic seed-shuffled order. Run all four families with the same policy/grammar/budget; seven VM conditions plus independent baseline, one preregistered seed per family (base seed+100+family position). Report OR separately; new-family generalization requires exact success on AND, XOR or XNOR. No retained state from public tasks. No changes after sealed outcomes.

Interpretation: both mechanisms are development-authored fixed search algorithms. Improved synthesis would not demonstrate invention of a search strategy or meta-learning. Negative results remain valid. The integrity premise is corrected separately, not by rewriting 006C.
