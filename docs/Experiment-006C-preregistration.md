# Experiment 006C — preregistration before first synthesis pilot

This file is written before any 006C learner execution. Initial code is development-authored, with zero live teacher calls; no independent teacher invention is claimed.

Generic vocabulary: NOP, MOV, ADD, SUB, GT, CONST, JZ, JMP. Three four-byte computation cells use registers R0..R3, immediate values 0..3, and branches to any cell or the common output epilogue. Fixed framing only pairs source-identified/correlated inputs, loads two predicates and writes an output. Neutral cells are all NOP and initially compute constant zero. No target-specific solution sequence is stored.

The VM constructs bytes in private RAM with indirect loads/stores, draws operation types/operands/branches using a generic byte recurrence, STAGEs and CBEGINs proposals, receives separate CTRIAL validity and training score, and chooses strictly improving scores through CCOMMIT. The supplied generation rule does not learn. This is bounded search within a supplied vocabulary, not invention of mutation rules.

Budget: 64 proposals per task, 4 training outputs and two deterministic fork replays per trial, 4096 trial instructions, 128 trial events. No post-result budget or vocabulary expansion. Three public seeds 6006/6007/6008 (or the CLI seed plus 0/1/2).

Public task: OR of two predicates input>127; four training pairs from {0,128} squared. Public discriminating held-out pairs are {1,127,129,255} squared (16 pairs), no rewards. These distinguish constants and copying one input. Sensors contain the generic comparison, receiver does not contain OR/XOR/etc. Single computing neuron is sufficient; no strict distributed necessity is claimed.

Conditions: full, no code modification, no structural plasticity, no feedback, initial scaffold as-is; separate host generic search baseline, same vocabulary and candidate budget. Baseline is read-only analysis and may never supply bytes to the VM learner. Candidate order is deterministic; results must disclose that feedback affects acceptance/stopping, not acquisition of a new search strategy.

Public gate before sealed targets: at least one full seed must install a new nonconstant-only program structure, evaluate at least two distinct executable opcode/branch structures, score 16/16 held-out, and suffer degradation under clean receiver-code ablation. Otherwise report FAIL and do not generate sealed tasks.

Only after that gate, initialize and freeze all sealed-task learners before deriving targets from AND/OR/XOR/XNOR truth-table families. Generate exact masks only after freeze, expose training-only scalar correctness, and keep held-out labels in the environment evaluator. Same predeclared held-out pairs and budgets. Masks are task generators, never solution-program tables. Boolean training covers all truth patterns: held-out byte pairs test within-domain predicate transfer, not unseen Boolean patterns.

Primary narrow PASS requires a successful sealed task, a new installed opcode/branch composition absent from initial executable programs and the stored neutral frame, exact candidate/feedback/trial/commit provenance, and code-ablation degradation. All failures and controls must be reported. No repair after sealed results.
