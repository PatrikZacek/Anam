# ANAM Experiment 006D — Search Policy Improvement

Date: 2026-11-05. Branch: experiment/006d-search-policy, created from the existing experiment/006-algorithm-synthesis worktree without resetting, stashing or discarding pending work.

**Scientific result: FAIL.** Integrity, space analysis and generator engineering passed. Neither new VM policy solved public OR in any of three preregistered seeds. Sealed evaluation is BLOCKED_BY_PUBLIC_GATE; zero sealed tasks were generated. Policies, budgets and grammar were not repaired after these results.

## Integrity investigation

The original seed-6008 copy-left interpretation and 12/16 result are consistent. Copy-left agrees with OR on 00, 10 and 11 and fails only on 01. Balanced input combinations do not mean balanced OR output labels: twelve expected ones and four expected zeros. The suggested 8/16 premise is incorrect. No scoring, execution or retained-state defect was found.

The audit reads original recorded input events, code and links, reconstructs all outputs, compares exact activation tick/actor/detail projections and final RAM, and repeats with fresh machines. Both stateful and fresh runs agree. All 20 preserved prior report/artifact hashes remain unchanged.

| x | y | left | right | expected OR | recorded replay | fresh replay | correct |
|---:|---:|---:|---:|---:|---:|---:|:---:|
| 1 | 1 | 0 | 0 | 0 | 0 | 0 | True |
| 1 | 127 | 0 | 0 | 0 | 0 | 0 | True |
| 1 | 129 | 0 | 1 | 1 | 0 | 0 | False |
| 1 | 255 | 0 | 1 | 1 | 0 | 0 | False |
| 127 | 1 | 0 | 0 | 0 | 0 | 0 | True |
| 127 | 127 | 0 | 0 | 0 | 0 | 0 | True |
| 127 | 129 | 0 | 1 | 1 | 0 | 0 | False |
| 127 | 255 | 0 | 1 | 1 | 0 | 0 | False |
| 129 | 1 | 1 | 0 | 1 | 1 | 1 | True |
| 129 | 127 | 1 | 0 | 1 | 1 | 1 | True |
| 129 | 129 | 1 | 1 | 1 | 1 | 1 | True |
| 129 | 255 | 1 | 1 | 1 | 1 | 1 | True |
| 255 | 1 | 1 | 0 | 1 | 1 | 1 | True |
| 255 | 127 | 1 | 0 | 1 | 1 | 1 | True |
| 255 | 129 | 1 | 1 | 1 | 1 | 1 | True |
| 255 | 255 | 1 | 1 | 1 | 1 | 1 | True |

## Program space and representation

Three four-byte cells operate on R0=left predicate, R1=right predicate, R2=0, R3=1; R2 supplies the output. Byte arithmetic wraps modulo 256. The canonical palette is NOP:1, MOV:16, ADD:16, SUB:16, GT:64, CONST:16, JZ:16, JMP:4. Registers and constants are restricted to 0..3. Branches target cell starts 110,114,118 or epilogue 122, never instruction operands. Writes to R0/R1 can destroy sensor data; writes to R3 can destroy the initial one. Later cells observe all earlier register changes.

There are 149 canonical cells and 3,307,949 byte-distinct programs, versus 134,217,728 raw three-token combinations in the redundant original encoding. All canonical single cells validate. Static enumeration finds 1,161,260 programs containing branches, 129,332 with statically unreachable cells and 618,795 with reachable potential cycles. Potential cycles are not proof of nontermination; conditional branches may exit.

Exact straight-line semantic analysis merges identical complete four-register states across all four binary inputs: 52, 1,478 and 30,730 states at depths 1,2,3; 13,66,273 distinct output vectors. This represents all 2,146,689 straight-line programs using 197,499 state transitions, and includes all 16 Boolean functions. It is not an exhaustive semantic classification of branching programs. Independent private witnesses for AND, OR, XOR and XNOR each pass 16/16 through the real VM. Only witness hashes/booleans/counts leave the analysis tool; witness code and rankings are not learner inputs.

## VM policies and provenance

Both policies are development-authored fixed search algorithms. The communication frame and transaction descriptor are reused from 006C. No live teacher calls occurred; no teacher-independent authorship or meta-learning is claimed. Core freezes before training assignment. Learner APIs accept only strategy, seed and control condition, never witness code or a target implementation.

Systematic traversal stores a base-149 cursor and updates a triangular bijection inside VM instructions. The mapping and fixed constants are preregistered. The first 256 VM candidate byte sequences exactly match a separately computed read-only traversal oracle. A mathematical bijection establishes full-space uniqueness; the VM test measures 256 candidates including a carry boundary, not execution of all 3.3 million candidates.

Diversity search retains four local genomes with scores, cycles eight mutation modes (replacement, operand changes, ordering, branching, restart and cross-bank fragments), and checks an exact 16-genome recent ring. Local branches retain neutral or better candidates without overwriting the global best; exploratory lower-than-global scores are permitted. At most four raw duplicate retries occur per episode. A 16-bit Weyl generator has a proven/tested 65,536-draw state period; this does not imply a unique candidate sequence. High-byte token projection is biased and nearby seeds may share streams.

Candidates are encoded into private RAM using actual neuron instructions, then STAGE/CBEGIN/CTRIAL evaluate and CCOMMIT publishes only a strict global improvement. The host schedules episodes, enforces budgets and records evidence. Conventional C# traversal lives in separate analysis machines and cannot send candidates to learner machines. Analysis/learner separation is an API/data-flow boundary within one trusted process, not an OS security sandbox.

RAM allocation: candidate frame 0..131; recent genomes 132..179; four banks 180..191; transaction descriptor 192..204; bank scores 205..208; initialization 209; cursor/current tokens 210..215; episode and feedback state 216..220; ring/bank/mode/random/encoding state 222..237; generated/duplicate counters 238..241; carry state 242..244; retry/selection 245..247; commit status 251; best genome 252..254; exhaustion 255. Execution resumes across activations from VM RAM; process-restart restoration is not claimed. Cost/semantic signatures are audit observations, not new learner feedback.

## Public measurements

Training inputs are {0,128} squared; held-out inputs are {1,127,129,255} squared, predicates >127. The learner receives validity and aggregate training score 0..4. Held-out labels never return to the learner. This tests boundary-crossing raw inputs but not unseen Boolean combinations: all four predicate combinations occur during training.

| Seed | Policy | Evaluated / unique | Executable structures | Behaviors | Invalid | Best /4 | Held-out /16 | Installs | VM instructions including trials |
|---:|---|---:|---:|---:|---:|---:|---:|---:|---:|
| 6006 | original | 64 / 32 | 24 | 3 | 16 | 3 | 12 | 2 | 120,685 |
| 6006 | systematic | 256 / 256 | 218 | 17 | 38 | 3 | 12 | 2 | 357,845 |
| 6006 | diversity | 247 / 246 | 214 | 20 | 31 | 3 | 12 | 2 | 433,722 |
| 6007 | original | 64 / 32 | 21 | 6 | 22 | 3 | 12 | 2 | 142,011 |
| 6007 | systematic | 256 / 256 | 216 | 14 | 40 | 3 | 12 | 2 | 364,927 |
| 6007 | diversity | 247 / 246 | 214 | 20 | 31 | 3 | 12 | 2 | 433,722 |
| 6008 | original | 64 / 32 | 22 | 4 | 20 | 3 | 12 | 2 | 135,001 |
| 6008 | systematic | 256 / 256 | 216 | 16 | 40 | 3 | 12 | 2 | 364,915 |
| 6008 | diversity | 247 / 246 | 214 | 20 | 31 | 3 | 12 | 2 | 433,722 |

Every new-policy full case executed 256 episodes. Systematic search evaluated 256 unique programs (0% duplicates). Diversity generated 283 raw genomes, rejected 36 locally, evaluated 247, and saw 246 globally distinct programs (0.405% duplicate rate). Its recent ring intentionally does not remember all historical candidates. No perfect-training candidate existed in any evaluated stream, so publication/selection did not discard an observed perfect solution.

At the matched 64-episode prefix, original search had 64 evaluations/32 unique; systematic 64/64; diversity 56/56. All best scores were 3/4. Expanded budgets improved coverage, not solution rate. The full budgets are not equal to the original 64-episode budget; prefix figures provide the comparable exploration view.

All nine full cases installed two programs, created two links, recruited zero neurons and ended at 12/16. Neutral-cell code ablation reduced them to 4/16, demonstrating the causal usefulness of partial logic, not a correct OR algorithm. No live VM faults, rejected commits or post-freeze Core mutations occurred; evaluation preserved code and topology.

| Control (all three seeds) | Evaluated attempts per seed | Installs / links | Held-out | Interpretation |
|---|---:|---:|---:|---|
| No code modification | 256 | 0 / 0 | 0/16 | Proposals rejected by permission checks; no executable trials |
| No structural plasticity | 256 | 0 / 0 | 0/16 | Required graph changes rejected; no executable trials |
| No feedback | 256 | 0 / 0 | 0/16 | Same systematic search, score hidden, no installation |
| Initial scaffold only | 0 | 0 / 0 | 0/16 | Search never activated; receiver not ready |

Zero means no ready output as well as possible value mismatch, not a measured all-zero classifier. Controls use systematic search; corresponding diversity ablations were not run. Failure counts include proposals denied before execution, distinguished by status in complete traces.

The conventional host baseline independently generated the same systematic order in isolated trial machines: 256 unique candidates per seed, valid counts 218/216/216, behaviors 17/14/16, training 3/4 and held-out 12/16 throughout. Trial instruction totals 269,320 / 276,436 / 276,444 and events 7,136 / 7,080 / 7,088 match the systematic VM cases. Host generation CPU work is not compared to virtual ISA instructions. Per-condition measured CPU and working sets are in results.json; these are nondeterministic observations.

### Installed computation cells

These are post-run observations, never preloaded solutions. Cell hex contains all twelve bytes, including padding. Full SHA-256 identities and commit histories are in results and postrun-analysis JSON.

| Seed | Policy | Cell bytes (hex) | Decoded operations | Commit attempts (score) |
|---:|---|---|---|---|
| 6006 | original | 030102000202010003000100 | MOV R1 R2; CONST R2 1; MOV R0 R1 | 1 (1/4), 20 (3/4) |
| 6006 | systematic | 060003030603030102020100 | GT R0 R3 R3; GT R3 R3 R1; CONST R2 1 | 1 (1/4), 19 (3/4) |
| 6006 | diversity | 000000000602000200000000 | NOP; GT R2 R0 R2; NOP | 1 (1/4), 2 (3/4) |
| 6007 | original | 040203000601030000000000 | ADD R2 R3; GT R1 R3 R0; NOP | 1 (1/4), 9 (3/4) |
| 6007 | systematic | 060100000603030102020100 | GT R1 R0 R0; GT R3 R3 R1; CONST R2 1 | 1 (1/4), 19 (3/4) |
| 6007 | diversity | 000000000602000200000000 | NOP; GT R2 R0 R2; NOP | 1 (1/4), 2 (3/4) |
| 6008 | original | 087600000302030004020000 | JMP 118; MOV R2 R3; ADD R2 R0 | 1 (1/4), 2 (3/4) |
| 6008 | systematic | 060100010603030102020100 | GT R1 R0 R1; GT R3 R3 R1; CONST R2 1 | 1 (1/4), 19 (3/4) |
| 6008 | diversity | 000000000602000200000000 | NOP; GT R2 R0 R2; NOP | 1 (1/4), 2 (3/4) |

Systematic final programs all assign the constant one to R2; diversity final programs compute the left predicate. They are partial strategies. The nine candidate-stream hashes differ, including diversity seeds; coincident aggregate metrics do not mean byte-identical streams. All executable-trial failures in full cases report candidate VM fault or unfinished queue; these rejected sandbox faults are distinct from the zero live learner faults.

## Validation and resource accounting

Build: dotnet build Anam.sln -m:1, zero warnings/errors. Full test executable: PASS, including Experiments 001–006 and new canonical vocabulary, VM traversal/carry/resume, duplicate coverage, Weyl period, deterministic mutation, witness isolation and versioned cap tests. Short CLI phases a and b both PASS; the full scientific run FAIL is expected and returns nonzero through the existing CLI exit wrapper.

The full run used 9,218.75 ms process CPU and 213,082,112 bytes peak working set (203.2 MiB). It completed within the 60-second cancellation deadline and sampled 512-MiB ceiling. These are application limits, not OS hard quotas. Eight neurons, 256 RAM bytes/unit, 4096 code bytes/unit, 8192 instructions/live activation, and existing trial/event/memory limits remain. Circuit limit contract version 2 opts into 256 attempts; default version 1 retains its 128 maximum and existing 64 default.

Full evidence is streamed case by case directly to gzip, with bounded audit buffers released between cases. Records include initial/final snapshots, candidate bytes/hashes, author/instruction offsets, validity and real/exposed scores, all trial replay evidence, commits, live audit events, episode score history and held-out rows. It is semantic VM audit evidence, not a dump of every individual opcode execution.

Two independent executions produced byte-identical compressed traces: SHA-256 6C79A729F30526802B39192AFAB9CB9F15C2D6EE16DB3D2AF9A0D19B33355B4D. Timing and working-set measurements are excluded from deterministic traces and retained in compact summaries. The manifest hashes source, project and evidence artifacts. Prior 006C traces and report are unchanged.

## Interpretation and remaining limits

1. Candidate-generation correctness: PASS for bounded measured traversal and mutation mechanics; full grammar traversal is mathematically characterized but not run in the VM.
2. Search diversity: improved substantially in byte sequences, executable structures and observed behavior. Byte novelty is not semantic novelty.
3. Functional synthesis: FAIL for correct OR. Partial new compositions were installed and causal, but none passed the task.
4. Generalization to unseen raw inputs: only 12/16; exact generalization FAIL.
5. New algorithm family: NOT MEASURED; sealed gate blocked all such evaluations.
6. Structural adaptation: two links published through VM transactions; fixed requested topology, no discovered topology or neuron recruitment.
7. Learning efficiency: no evidence of improved time-to-solution; no strategy found a solution. More diversity consumed more VM work.

The main bottleneck is the supplied exploration policy within the bounded search budget. Only about 0.0077% of the canonical space is sampled by a systematic run. The representation can express every intended family and communication passes independent hardware tests. Aggregate feedback plus local retention may still create plateaus; this pilot does not causally separate insufficient budget from poor ordering or insufficient feedback. Since no evaluated candidate scored 4/4, there is no evidence that global candidate selection lost a solution. No grammar/budget/seed changes were made to rescue the failed run.

Adjacent diversity seeds must not be treated as independent statistical evidence: their measured metrics coincide and the high-byte random projection weakens seed separation. The 16-entry duplicate ring permits older repeats. Trial isolation relies on existing 006B tests and deterministic replay; no independent adversarial security proof is claimed. Temporal pairing inherits tested 006A semantics; this benchmark does not remeasure every loss/reorder/latency scenario. A single computing receiver accesses both predicates, so strict distributed computational necessity is not established.

**Final answer:** Anam created and installed new, partially useful instruction compositions after Core freeze, but did not create a composition that solved the required public problem. It therefore did not demonstrate a necessary new composition solving an unseen new-family problem. No intelligence, consciousness or meta-learning claim follows.

## Reproduction

From D:/02_DEV/GIT/Anam:

~~~powershell
dotnet build Anam.sln -m:1
dotnet run --project tests/Anam.Tests --no-build
dotnet run --project src/Anam.Cli --no-build -- --experiment 6d --phase a --provider reference --seed 6006 --report results/reproduce-006d-a-results.json
dotnet run --project src/Anam.Cli --no-build -- --experiment 6d --phase b --provider reference --seed 6006 --report results/reproduce-006d-b-results.json
dotnet run --project src/Anam.Cli --no-build -- --experiment 6d --phase all --provider reference --seed 6006 --report results/reproduce-006d-results.json
~~~

Phase c runs only public comparisons; d/all conditionally permit sealed work only after success. Use new output paths to preserve original evidence.

## Changed source files and compatibility

Existing-source changes specific to 006D: CLI parsing/dispatch, tests entry point, and the opt-in CircuitTrialLimits contract. No ISA opcodes, 006C policy, scoring or earlier experiment semantics were changed. Other pending work shown by Git predated this experiment and was retained. New code is separated into integrity/space analysis, VM emitters, network/runner/evaluation, isolated conventional baseline, report DTOs, CLI and tests.

- src/Anam.Cli/Experiment006DCommand.cs
- src/Anam.Experiments/Experiment006DBaselineSummary.cs
- src/Anam.Experiments/Experiment006DBaselineTrace.cs
- src/Anam.Experiments/Experiment006DBaselineTrial.cs
- src/Anam.Experiments/Experiment006DCaseRunner.cs
- src/Anam.Experiments/Experiment006DCaseSummary.cs
- src/Anam.Experiments/Experiment006DCaseTrace.cs
- src/Anam.Experiments/Experiment006DConventionalSearch.cs
- src/Anam.Experiments/Experiment006DEpisode.cs
- src/Anam.Experiments/Experiment006DEvaluation.cs
- src/Anam.Experiments/Experiment006DGenerationProbe.cs
- src/Anam.Experiments/Experiment006DGenerationReport.cs
- src/Anam.Experiments/Experiment006DGrammar.cs
- src/Anam.Experiments/Experiment006DHeldOutRow.cs
- src/Anam.Experiments/Experiment006DIntegrityAudit.cs
- src/Anam.Experiments/Experiment006DIntegrityReport.cs
- src/Anam.Experiments/Experiment006DIntegrityRow.cs
- src/Anam.Experiments/Experiment006DMeasurement.cs
- src/Anam.Experiments/Experiment006DMutationEmitter.cs
- src/Anam.Experiments/Experiment006DNetwork.cs
- src/Anam.Experiments/Experiment006DProgramSpace.cs
- src/Anam.Experiments/Experiment006DProof.cs
- src/Anam.Experiments/Experiment006DRunner.cs
- src/Anam.Experiments/Experiment006DRunSummary.cs
- src/Anam.Experiments/Experiment006DScaffold.cs
- src/Anam.Experiments/Experiment006DSearchMetrics.cs
- src/Anam.Experiments/Experiment006DSpaceReport.cs
- src/Anam.Experiments/Experiment006DTraversalBaseline.cs
- src/Anam.Experiments/Experiment006DTraversalEmitter.cs
- src/Anam.Experiments/Experiment006DVmEmitter.cs
- tests/Anam.Tests/Experiment006DTests.cs
- src/Anam.Cli/CliOptions.cs
- src/Anam.Cli/Program.cs
- src/Anam.Engine/CircuitTrialLimits.cs
- tests/Anam.Tests/Program.cs
