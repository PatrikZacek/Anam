# Experiment 007-D — VM-native joint learner

**007_D_ENGINEERING_PASS.** A VM-executed policy starts with two HALT-only endpoints, constructs both candidate programs in RAM, stages them through 007-C, runs joint isolated trials, and atomically publishes only improving program sets. In the declared restricted grammar it finds the complete half-adder after **157 joint candidates**, with **4/4 training and 16/16 held-out raw-input cases**. Every candidate byte is reconstructible from actual VM writes. The host does not generate or select runtime candidates.

This is an engineering demonstration of joint program synthesis in a **small development-authored grammar**. It is not the unrestricted 006D/006F search space, a learned search algorithm, autonomous topology discovery or a scientific Experiment 007 PASS.

VM_NATIVE_JOINT_SYNTHESIS = ENGINEERING_DEMONSTRATED_IN_RESTRICTED_GRAMMAR; CONFIRMATORY_JOINT_SYNTHESIS = NOT_RUN; AUTONOMOUS_TOPOLOGY_DISCOVERY = NOT_RUN; SEALED_TRANSFER = NOT_RUN; SCIENTIFIC_FREEZE = NOT_FROZEN.

## Starting point and preservation

The checkpoint continues 007-C on experiment/007d-vm-native-joint-learner. Prior work remains uncommitted and preserved; no reset, stash, discard or commit was performed. Base branch: experiment/007c-atomic-multi-program-transactions. The shared Git HEAD remains b00c04dc8fd5cb580d1eee6b1ff40cf9fe680f41; actual source preimages in the manifest identify the uncommitted engineering base.

The audit covered 007-B joint evaluation/observation, 007-C staging/publication, existing 006D VM emitters and traversal, neutral computation framing, input handling, RAM and replay. No Engine, Core, CLI, ISA, protocol or transaction implementation is changed. Five additive Experiments classes implement the compiler, network, state view, wake-up runner and private evaluator; tests use the existing executable. All **62 prior evidence files** are unchanged. Original 007, 007-B and 007-C compressed traces reproduce byte-for-byte.

## Declared grammar and policy

Policy version 1 defines 16 syntax programs per endpoint and 256 ordered program pairs. It reuses the unchanged 132-byte neutral source/correlation frame and its input ABI: R0=A, R1=B, R2=0, R3=1. Three four-byte computation cells remain available; this restricted policy selects the first two and leaves the third NOP.

| Cell | Runtime choices |
| --- | --- |
| Arithmetic | NOP; MOV R0 R1; ADD R0 R1; SUB R0 R1 |
| Predicate | GT R2 R0 R2; GT R2 R0 R3; GT R2 R2 R0; GT R2 R3 R0 |

Short instructions are padded with NOPs. Byte arithmetic, including subtraction wrap, retains existing VM semantics. The policy contains a generic opcode/operand decoder and neutral communication frame, not a truth table, target function ID, private witness program, target-ranked candidate list or reference-analysis result. Compile/Create accept a traversal start and explicit ablation settings, not expected labels. Function masks appear only in evaluator code and tests. The final discovered program strings are not embedded as contiguous policy byte sequences; stronger provenance comes from reconstructing every STAGE buffer from executed writes.

The grammar is an explicit inductive bias chosen for a bounded engineering checkpoint. It is substantially narrower than the existing 149-cell grammar and does not establish general autonomous algorithm invention. Its actual limit is measured: the constant-true/constant-true target exhausts every pair without reaching 4/4.

Each VM activation constructs one joint candidate. An eight-bit cursor maps its low nibble to the first endpoint's genome and high nibble to the second; VM division/branches decode both. The cursor increments modulo 256 and a separate 16-bit attempt counter bounds traversal. Start 0 is the reference; start 37 checks rotated traversal and checkpoint restoration. No seed was selected using held-out success, and no statistical seed study is claimed.

Candidate order is fixed enumeration. Aggregate reward controls acceptance and stopping, not generation order. The policy retains its best score and accepted genome pair in RAM. It calls CTRIAL and accepts a set only when execution is valid and the exposed joint score strictly exceeds the retained score. CCOMMIT publishes both programs; CABORT discards the rest. The VM sets its done flag at score 4 or after 256 attempts. This is reward-gated enumerative synthesis, not a learned search procedure or fragment-recombination policy.

## Runtime/host boundary and initial state

Experiment007DNetwork installs only two generic predicate sensors (0, 2), two neutral HALT endpoints (1, 4), and the generic policy (3), then freezes Core. Eight neurons and 256 bytes RAM per neuron remain allocated. Four host-authored sensor-to-endpoint links are installed before freeze. No endpoint starts with a solution; no topology or neuron recruitment is learned.

Experiment007DRunner sends a constant zero-valued wake-up to neuron 3 and advances logical time. It stops on the VM-owned done flag or a caller hard activation limit. It accepts no labels, synthesizes no bytes, computes no fitness and issues no Core mutation. Runtime candidate arithmetic, writes, staging, trial requests, acceptance decisions and commit calls execute in the VM. The policy program itself remains unchanged after freeze.

The runtime emits two successive 132-byte STAGE buffers per proposal; 007-C holds the pair in bounded owned slots. Each proposal replaces both configured endpoint IDs and makes no link edits. Existing isolated trial and atomic commit semantics are reused unchanged. No expected values or private reference bytecode enter the learner through the evaluator response.

## Training, feedback and held-out isolation

The evaluator privately supplies expected pairs for all four combinations of raw inputs 0 and 128. For the reference, output 1 is Sum and output 4 is Carry; the generic compiler/network has no such function mapping. The VM receives only execution validity and aggregate 0–4 score from CTRIAL. Version-2 behavior records contain actual output observations, but this policy never reads that region to select candidates.

The no-score control disables only aggregate correctness feedback; actual observations remain enabled and are ignored by this policy. Its private evaluator eventually encounters correct candidates, while exposed scores stay zero and no program is accepted. Changing the private label pair under disabled aggregate feedback leaves complete learner RAM and policy bytes identical. A missing-training control leaves feedback cleared and cannot publish a program.

Held-out evaluation restores a detached machine checkpoint and delivers sixteen pairs drawn from {1,127,129,255}. It never wakes the learner and cannot modify the live learner, score, trace or program selection. These values map to the same four Boolean input combinations covered during training; success demonstrates raw-input/transport robustness, not unseen logical-task or sealed transfer. Concurrent learned-output checks also run on a detached copy, including correlations completing in reverse order.

## Provenance and acceptance trace

All candidate-frame writes use traceable STI instructions. The test reconstructs RAM from ram-write audit entries and requires every STAGE payload to match exactly. It then checks both owned staging copies against each prepared proposal, all replay/isolation results, strictly increasing committed scores and the final installed bytes against the last accepted proposal. All Core events occur at initialization; every post-freeze mutation is attributed to the VM policy. The runtime audit and every primary joint trial are included in the compressed trace.

| Accepted candidate | Joint score |
| --- | ---: |
| 1 | 1/4 |
| 2 | 2/4 |
| 13 | 3/4 |
| 157 | 4/4 |

Four accepted sets cause eight program writes: both endpoints change atomically on every accepted improvement. The final pair has genomes 12 and 9; these are discovered syntax IDs, not supplied labels. No staged work remains when learning completes. Rejected candidates neither import fork RAM/reward nor overwrite accepted live programs.

## Controls and bounded failure

| Condition | VM attempts | Retained score | Held-out | Commits |
| --- | ---: | ---: | ---: | ---: |
| Reference half-adder | 157 | 4/4 | 16/16 | 4 |
| swapped-output-functions | 202 | 4/4 | 16/16 | 4 |
| other-functions-OR-XNOR | 249 | 4/4 | 16/16 | 4 |
| no-score | 256 | 0/4 | 0/16 | 0 |
| no-code | 256 | 0/4 | 0/16 | 0 |
| no-publication | 256 | 0/4 | 0/16 | 0 |
| outside-restricted-grammar | 256 | 3/4 | 12/16 | 2 |
| start-37-resume | 120 | 4/4 | 16/16 | 3 |

The swapped-output and OR/XNOR tasks use exactly the same target-independent policy and seed. Both learn their ordered outputs. No-score and no-publication controls enumerate all 256 syntactically distinct pairs and privately encounter a correct pair, but retain neutral live endpoints. No-code fails at staging because editing is disabled; it still exhausts the VM-owned bounded attempt counter without publishing anything. These are mechanical causal controls, not a preregistered scientific policy comparison.

The outside-grammar constant-true pair achieves only 3/4 and 12/16 after exhaustive coverage. That is recorded as an unsolved target, not promoted to success. Missing outputs under neutral controls remain unready and cannot become valid zeros.

## RAM and resource bounds

| Learner RAM | Purpose |
| --- | --- |
| 0–131 | One reusable neutral-framed candidate program |
| 132–150 | 19 bytes of initialization, cursor, done/attempt counters, best/current genomes, scores/status and decoder state |
| 151–159 | Unused |
| 160–170 | Reused stage descriptor and 11-byte complete-set descriptor |
| 171–199 | Unused |
| 200–243 | Existing 44-byte actual behavior response; not read by this policy |
| 244–255 | Unused |

The policy bytecode is **1508 bytes**, below the unchanged 4096-byte program cap. Neuron RAM stays **8 × 256 bytes**; candidate frames remain 132 bytes. Existing 007-C storage holds two programs/264 bytes per author. Trial configuration permits at most 256 proposals and 512 stage operations; the reference uses 314 stage operations. Existing event, instruction, snapshot, owner, fork and audit limits remain active. The runtime audit limit is 100,000; the reference emits 9986 entries. No unlimited learner-side queue or dictionary was introduced.

Reference learning charges **209798 VM instructions**, including **159920 isolated-trial instructions**, leaving 49878 policy/control instructions. There are **7536 private fork events** over two replays per training case. Live statistics count 157 learner wake-ups and zero live transmissions because candidate circuit execution happens in forks. Held-out and concurrency checks execute copied circuits; they are separate from the live learner counters. Faults are zero, final pending queue is zero, and live queue peak is 1.

Whole 007-D suite, including fresh replay, exhaustive controls, retained evidence and serialization: **5265.625 process CPU ms**, **4163.0663 wall ms**, **1569369672 managed allocated bytes**, **549343232 peak process working-set bytes**. Allocation is cumulative and is not retained learner RAM. Host trace/fork objects and CLR overhead dominate these measurements. Resource samples are excluded from deterministic traces. No speed or memory-efficiency improvement is claimed; all execution is CPU-only, without model APIs, Ollama or system-wide setting changes.

## Validation and replay

The solution builds with zero warnings/errors. The full executable passes 001–006F, original 007 feasibility, 007-B, 007-C and 007-D. New validation reports **511 assertions**, including repeated provenance checks, not independent scientific samples. Fresh-VM replay compares full primary state, all candidate/trial evidence, decisions and audit. A checkpoint after five candidates at start 37 resumes exactly, including policy RAM and budgets. A second OS process reproduces the compressed trace exactly. Cancellation before a wake-up preserves the machine.

Historical 007, 007-B and 007-C gzip traces match their preserved artifacts exactly. Engine source hashes are unchanged. Source, artifact, preimage and historical-evidence hashes are recorded in the 007-D manifest; earlier manifests/reports are not overwritten.

## Reproduction

From D:\02_DEV\GIT\Anam, with the existing .NET 10 dependencies:

```powershell
dotnet build Anam.sln -m:1 --no-restore
dotnet run --project tests/Anam.Tests --no-build
New-Item -ItemType Directory -Path results -Force
dotnet run --project tests/Anam.Tests --no-build -- 007d results/007d-first.json.gz
dotnet run --project tests/Anam.Tests --no-build -- 007d results/007d-second.json.gz
dotnet run --project tests/Anam.Tests --no-build -- 007c results/007c-replay.json.gz
dotnet run --project tests/Anam.Tests --no-build -- 007b results/007b-replay.json.gz
dotnet run --project tests/Anam.Tests --no-build -- 007-feasibility results/007-replay.json.gz
node scripts/verify-experiment007d.cjs results/007d-first.json.gz results/007d-second.json.gz --007c results/007c-replay.json.gz --007b results/007b-replay.json.gz --007 results/007-replay.json.gz
```

The standalone command runs this bounded engineering learner and its controls; it does not run the full scientific 007 benchmark. The verifier checks current sources/artifacts, preserved evidence and exact replays. Earlier source manifests remain frozen to their historical implementations; their artifact preservation is checked by the new manifest.

## Remaining scientific boundary

The result establishes an end-to-end VM-native joint search/selection/publication mechanism under fixed host scaffolding and a restricted grammar. It does not establish autonomous topology discovery, cooperative distributed computation, unrestricted program synthesis, learned search policy, broad transfer or general arithmetic ability. A separately scoped broader-grammar and resource-matched evaluation, with preregistered controls and an explicit scientific protocol, is required before a scientific Experiment 007 claim. No next phase or scientific freeze is started automatically.
