# ANAM Experiment 005 — Autonomous distributed learning pilot

Research date: 2026-11-05. Branch: `experiment/005-distributed-learning`.

## Outcome and scope

The bounded pilot demonstrates **feedback-triggered VM construction of a supplied program template, recruitment, two new synapses, three-neuron computation, and autonomous threshold adaptation**. It does **not** demonstrate discovery of a new algorithm, a learned search strategy, or meta-learning. The central research objective is **not met**.

There are two material departures from the requested strong experiment. First, separate sensor access makes communication necessary, but this benchmark does not prove that forwarding both inputs to one computing neuron exceeds the permitted memory/instruction budget. Second, the algorithm and finite search grammar are supplied in the initial scaffold. Successful target adaptation is therefore not discovery of a previously unspecified algorithm. These are experimental limitations, not successful substitutes for those requirements.

005A passes its implemented hardware/functionality gate, but **fails the stronger resource-exclusion requirement**. B/C were run as explicitly limited exploratory measurements after that functionality gate; they must not be described as satisfying the full requested prerequisite. No benchmark, scaffold, target generator, budget, stopping rule or scoring rule was changed after the sealed run. Later edits only added compact analysis, streamed JSON output, and strengthened an ISA representability test.

| Acceptance criterion | Result and evidence |
|---|---|
| Distributed computation | **PASS within the measured topology**: two sensor neurons compute independent comparisons and a third combines them. Both sensor computation ablations impair accuracy. **FAIL** for a proven single-computing-neuron resource exclusion. |
| Autonomous program synthesis | **PASS only for VM-native template construction/deployment**: RAM writes, STAGE, TRIAL, RECRUIT produce a new functional neuron program. **FAIL** for autonomous invention/search of instruction sequences beyond the supplied template. |
| Structural adaptation | **PASS, narrow**: failed-batch feedback causes recruitment and two VM-created links that enable execution. No learned topology search, link removal, bypass or strengthening is demonstrated. |
| Task adaptation | **PASS within the supplied threshold-composition grammar**: 9/9 fresh target instances converge after teacher freeze. **FAIL** for discovery of an algorithm outside that grammar. |
| Generalization | **PASS, within-family**: 900/900 disjoint odd-input evaluations, including immediately below/above every candidate threshold. |
| Learning transfer | **FAIL**: retained state takes 91 episodes versus 84 fresh, and retains only constants, counter phase and topology. |
| Meta-learning | **FAIL**: search logic is unchanged and teacher-authored; new-family XOR fails in both conditions. |

The JSON criterion strings deliberately qualify their narrow PASS results. They are not an overall PASS for the stronger research objective. A successful run exit code indicates completed measurement, not scientific success.

## Repository review and architecture

The starting branch was `experiment/004-learning-to-learn`, with substantial uncommitted 003B/004 implementation and documentation. All 48 existing executable tests passed before implementation. The requested 005 branch was created in place without reset, stash, commit, deletion, or replacement of previous experiment artifacts. Existing edits were preserved; shared files were changed using targeted anchors.

Architecture remains:

- **Engine:** bounded virtual hardware, interpreter, memory, events, local topology, validation, audit and snapshots. No new ISA instructions were introduced.
- **Core:** existing one-shot ChatGPT-authenticated Codex transport and lesson validator. `TeachAsync` now accepts an optional curriculum; its default 004 prompt and schema remain unchanged.
- **Experiments:** scaffold compilation before freeze; environment-only inputs/rewards; public validation, task generation, controls, fresh/retained comparisons, read-only analysis.
- **CLI:** explicit provider/phase, cancellation, low process priority, durable lesson, streamed JSON and compact metrics.
- **Tests:** all legacy tests plus public 005A/B/C checks. No test invokes a model.

Engine changes separate permission to mutate an existing program from structural plasticity. `SelfModificationEnabled=false` now also denies generalized COMMIT/RESTORE, while leaving candidate construction/TRIAL and new-neuron recruitment available. `StructuralPlasticityEnabled=false` blocks recruitment, explicit links, implicit reinforcement/decay/pruning and forgetting without disabling local code mutation. Existing 004 all-frozen behavior remains available. A denial test verifies that an existing program cannot be replaced through COMMIT when self-modification is off.

## Preregistered pilot task and scaffold

There are 1,000 neurons. Neurons 0 and 2 receive independent environmental byte inputs x and y. They cannot read each other's RAM. Initially only these two are programmed; there are no synapses. Each sensor computes `1 + [input > local threshold]`, where the candidate thresholds are 32, 64, 96 and 128. Outputs 1/2 avoid the VM's suppression of zero-valued transmissions.

The environment scores `2 + [x > k_left] + [y > k_right]` in neuron 1 RAM[0]. It supplies only a one-bit all-correct batch reward to neurons 0 and 2. It never sends target thresholds, correct outputs, selected candidates or program bytes to the learners.

On the first failure, neuron 0 executes literal-byte CONST/STR construction of a two-event accumulator in its RAM, STAGE, scratch TRIAL, RECRUIT and LINK. Neuron 2 executes its own LINK. The normal allocation is neuron 1, with links 0→1 and 2→1. The child stores the first decision and adds the second. Both comparisons and combination affect the output; this is more than spike forwarding.

After construction, failure advances neuron 0's threshold every failure and neuron 2's threshold every four failures, using neuron-executed PEEK/POKE. This is a preauthored two-coordinate counter over 16 candidates. There is no host candidate selection or host modification after a machine's Core freezes. Successful feedback preserves current code. Retained machines preserve programs, RAM/counters, topology and the child; fresh machines receive identical initial code and empty topology for each task.

The scaffold supplies the decomposition, accumulator algorithm, candidate grammar, allocation convention and enumeration schedule. The child bytes are copied from that supplied template. **This is not open-ended distributed program synthesis.** Structural insufficiency is handled by the preauthored rule “failed batch and not yet connected → construct”; no learned diagnosis is claimed. The network neither discovers a topology nor rejects/replaces unsuccessful structures. SAVE/RESTORE, general PATCH/COMMIT search and LINK removal are not used by this lesson; existing hardware remains tested by 004. All candidate TRIALs in this pilot are execution-validity checks, not local proofs of task correctness.

Public 005A uses (32,32). Public B/C validation fixtures use (64,96), then (32,64), plus a publicly specified XOR challenge. The sealed run uses seeds **5005, 5006, 5007**, three generated composition targets and one XOR target per seed. Sealed target generation occurs only after the accepted scaffold is saved and the teacher is frozen. The public domain definitions are visible; exact generated target instances and labels were not shown to the CLI teacher. This is procedural separation, not a cryptographically isolated evaluation authority.

Training is the Cartesian square of `{0,32,34,64,66,96,98,128,130,254}`: 100 pairs. Evaluation independently uses the Cartesian square of `{1,31,33,63,65,95,97,127,129,255}`: 100 pairs. No input pair is shared. Training includes exact thresholds; evaluation covers both immediate sides of every boundary. Neither set is selected after results are seen. Evaluation has no rewards. Zero held-out code/topology mutations were observed. The two sets cover the same byte domain, so this is within-domain generalization, not extrapolation.

Each task allows 18 batches of 100 training pairs, at most 18 one-bit rewards to each sensor, plus 100 evaluation pairs. Early stopping occurs when a full training batch is correct. Conditions use identical tasks, pair order and ceilings; stopping naturally yields different actual work. Teacher-only/no-feedback intentionally begin with an unconstructed topology and cannot initiate construction. Their failure is not evidence of superiority over a fully precompiled conventional solution.

## 005A — Measured construction and causal interventions

| Condition | Converged | Held-out correct | Training episodes |
|---|---:|---:|---:|
| Full | yes | 100/100 | 2 |
| No self-modification | yes | 100/100 | 2 |
| No structure | no | 0/100 | 18 |
| No feedback | no | 0/100 | 18 |
| Teacher-only | no | 0/100 | 18 |
| Left comparison ablated | no | 20/100 | 18 |
| Right comparison ablated | no | 16/100 | 18 |
| Combiner position occupied by HALT | no | 0/100 | 18 |

Full A uses 5,322 training instructions, recruits one neuron and creates two synapses. No threshold changes are needed because public thresholds match the initial candidate. Consequently the no-self-modification control correctly passes A; it fails B.

Sensor ablations replace the comparison with a constant while preserving code offsets and sending. They are initial experimental interventions before each machine freezes, not host repairs. The combiner control occupies ID 1 with HALT before construction; recruitment then chooses another ID, while the other sensor still links to ID 1. This control therefore also perturbs allocation/topology and is **not a clean execution-only lesion of an already learned combiner**. The two sensor ablations provide the cleaner computational-necessity evidence. They do not establish that every alternative circuit requires the same distribution of computations.

## 005B — New target adaptation

| Condition | Converged tasks | Evaluation correct | Episodes | Training VM instructions | Existing-program mutations |
|---|---:|---:|---:|---:|---:|
| Full | 9/9 | 900/900 | 84 | 274,860 | 78 |
| No self-modification | 0/9 | 376/900 | 162 | 543,393 | 0 |
| No structural plasticity | 0/9 | 0/900 | 162 | 309,897 | 36 |
| No feedback | 0/9 | 0/900 | 162 | 291,600 | 0 |
| Teacher-only | 0/9 | 0/900 | 162 | 291,600 | 0 |

Each full fresh task recruits one combiner and creates two links. The successful runs use three computational neurons out of 1,000; scale is not a claimed benefit. There are no VM faults. No strengthened, weakened or removed synapses are observed. The construction template is trialed once per fresh full task; the subsequent candidate evaluations are whole-environment threshold batches, not TRIAL calls.

| Seed | Target order (left,right) | Fresh episodes | Conventional enumeration candidates |
|---|---|---|---|
| 5005 | (64,64), (32,128), (128,64) | 7,14,9 | 6,13,8 |
| 5006 | (128,96), (128,32), (64,64) | 13,5,7 | 12,4,6 |
| 5007 | (96,128), (96,64), (128,32) | 16,8,5 | 15,7,4 |

The explicitly separate conventional baseline enumerates the same 16 threshold pairs against the same training batches. It takes **75 candidates**, exactly the full network's 84 episodes minus nine construction episodes. Thus the network shows **no search-efficiency advantage beyond ordinary enumeration**. Baseline host instructions/CPU are not compared to VM instructions; its count measures candidate/batch work only. It does not select or install any network candidate.

## 005C — Retention and strategy transfer

| Seed | Fresh episodes | Retained episodes | Fresh excluding initial construction | Retained excluding initial construction |
|---|---:|---:|---:|---:|
| 5005 | 30 | 27 | 27 | 26 |
| 5006 | 25 | 25 | 22 | 24 |
| 5007 | 29 | 39 | 26 | 38 |
| Total | **84** | **91** | **75** | **88** |

Retention regresses by **8.3%** in episodes and **12.1%** in training instructions: **308,133 versus 274,860**. It performs 97 existing-program mutations versus 78 fresh. Structural reuse reduces recruitment from nine to three and link creation from eighteen to six, but does not offset the search regression. The retained search counters and constants affect enumeration order; they do not alter its learning mechanism. There is a small improvement on seed 5005, a tie on 5006 and a substantial regression on 5007. Three seeds are insufficient for broad statistical claims.

The independent family challenge is XOR of the two decisions, encoded as 3 when exactly one predicate is true and 2 otherwise. It is representable by the existing ISA: the sum 2/3/4 can be mapped to 2/3/2 using two GTs, ADD and SUB. An automated execution test verifies that mapping; the solution is **not installed into the learning networks**. The fixed sum grammar cannot produce that mapping.

Fresh and retained networks both converge on **0/3 XOR tasks**. Fresh scores 108/300 evaluation pairs (36%); retained scores 176/300 (58.7%). These partial scores do not establish successful task transfer. No scaffold or search-grammar repair followed the failed challenges.

## Teacher boundary and attribution

Exactly **one** live teacher interaction used the existing Codex CLI transport and ChatGPT authentication. There was no API-key fallback, Ollama, CUDA, llama.cpp or GPU inference.

This was explicitly an **acceptance/transcription** call: the development Codex session had authored the reusable scaffold, and the CLI teacher was instructed to return its assembly unchanged. Its explanatory text could differ. The CLI checked bytecode SHA-256 equality and would reject any code change without retry. It would be misleading to attribute independent algorithm invention to this teacher call. The same v1 schema is retained; its `arithmetic` and `decision` labels are documented compatibility aliases for left/right sensor roles in 005.

Accepted scaffold digest:

`65FC79C118444C7FC887F2214F902572DEA75C0DF1CC594C216041F808E1380A`

The teacher freezes irreversibly and the accepted lesson/interaction record is written before task generation. Each fresh machine installs only that accepted code during initialization and then freezes its own Core. No model object is available to the runner. Offline replay made zero model calls. Exact request, response, CLI events and authentication diagnostics are preserved; no credentials were copied.

Attribution is intentionally separated:

- **Teacher-generated/development-authored code:** initial scaffold, child template, finite search schedule and control fixtures.
- **Preauthored local algorithm:** distributed threshold enumeration and failure-triggered construction.
- **Neuron-generated candidates:** runtime RAM byte sequences and parameter candidates, constrained by that supplied template/grammar.
- **VM-native modifications:** recruitment, links and POKE changes, with actor, instruction offset, tick and before/after state.
- **Host validation/execution:** assembler/verifier/interpreter, scheduling, private input delivery, correctness oracle and reporting. The conventional baseline is isolated read-only analysis.

## Audit, reproducibility and resource limits

All **68 complete case records match** between live and replay, verified with per-case SHA-256 over serialized cases including every episode trace, evaluation input/output activation, and initial/final snapshots. Timing, process memory, provider text and live interaction count are intentionally excluded from that case identity comparison.

Each episode records correctness, reward, instruction count, activated/programmed neuron counts and exact VM audit entries. Evaluation records outputs and its complete trace. Activation entries include input value, event kind, actor, instructions and fault; operation entries link mutations to their issuing instruction. Initial/final snapshots retain programs, RAM, candidate buffers, saved-code slots, links, queue, counters and bounds. Reproduction uses the lesson and seeds; snapshots are diagnostic records, not a new arbitrary-snapshot restoration API.

The compact summary includes per-neuron instruction usage, mutation/recruitment/link counts, valid/invalid scratch trial counts, reward histories, structural reuse and baseline candidate counts. Trial instructions are charged to the caller. “Batch candidates” includes repeated configurations; it does not mean distinct newly synthesized programs. Active neuron counts are cumulative distinct activation counts, not instantaneous utilization percentages.

Limits remain 1,000 neurons, 512 code bytes/neuron, 256 RAM bytes/neuron, 256 instructions/event, 128 events/run, 128 pending events, 128 links, radius eight and a 150,000-entry audit cap per machine. Implicit decay/reinforcement are zero in the experiment. At most 18 training batches and one evaluation batch occur per case. The runner has a 60-second deadline, cancellation checks per input/run, and sampled five-CPU-second/task and 512-MiB working-set limits. CLI total deadline is 180 seconds including the teacher; the existing teacher transport has its own child limits and kills on timeout/cancellation. Ctrl+C preserves completed cases and an incomplete diagnostic; an interrupted partial case is not claimed as completed.

Replay measured **7,140.625 ms CPU** and **135,557,120 bytes peak working set** through runner completion. These figures exclude the teacher child and final serialization. The final CLI streams the large audit JSON to avoid constructing a second whole-report UTF-16 string; the original live run predates that reporting-only improvement. These are sampled application limits, not OS-enforced hard allocation limits. No hardware settings were changed or GPU temperature measurements claimed.

The ISA continues to expose no host files, networks, credentials, native processes or native memory. No new opcode was needed for this pilot. The inability of its fixed grammar to solve XOR is a scaffold/search limitation, not ISA non-representability.

## Architectural limitations exposed

1. TRIAL uses zeroed isolated RAM and suppresses communication. It cannot locally validate a stateful distributed network; this pilot relies on whole-batch environment reward instead.
2. Recruitment installs a candidate, but a neuron cannot directly patch another neuron's live code. Newly recruited units need their own adaptation logic; this child has none.
3. RAM addressing is static, and copying a child template requires many literal-byte instructions. The scaffold is already relatively large under the 512-byte limit. Generic compositional synthesis is not supplied by the present lesson.
4. Recruitment/link IDs are byte-addressed (0..254), despite 1,000 allocated units. Local radius and deterministic first-free allocation constrain topology exploration.
5. SEND provides no source identifier and drops zero output. The accumulator relies on the environment's fixed two-event order and successful delivery. Variable ordering, missing messages and resynchronization are not tested.
6. Only constants and local counter state adapt after construction. No instruction grammar, search schedule, reward estimator, structural selection policy or learning mechanism evolves.
7. The strict resource-exclusion benchmark and autonomous topology rejection/removal remain unimplemented. Solving them requires a separately specified experiment, not reinterpreting this result as proof.

These findings support the limited answer: Adam can execute a supplied distributed construction/search routine after teacher disconnection. This run provides no evidence that Adam learns to construct increasingly complex algorithms or improve its own learning strategy.

## Validation and reproduction

Build completed with zero warnings/errors. All **48 preserved regression tests** and the new **005 public validation suite** pass. New checks cover construction/provenance, links, sensor ablations, controls, deterministic replay, disjoint boundary coverage, cancellation, generalized mutation denial, B/C adaptation, retained structure, negative new-family transfer, frozen-Core invariants and executable XOR representability. Tests intentionally use public fixtures, not the sealed seeds.

```powershell
Set-Location D:\02_DEV\GIT\Anam
dotnet build Anam.sln -m:1
dotnet run --project tests/Anam.Tests --no-build

# Public 005A fixture, no model
dotnet run --project src/Anam.Cli --no-build -- --experiment 5 --phase a --provider reference --seed 5005 --report results/experiment-005a.json

# Recommended exact accepted-lesson replay, no model or API credentials
dotnet run --project src/Anam.Cli --no-build -- --experiment 5 --phase all --provider replay --plan docs/Experiment-005-lesson.json --seed 5005 --report results/experiment-005-reproduced.json

# Optional new single live acceptance call; no automatic fallback or retry
dotnet run --project src/Anam.Cli --no-build -- --experiment 5 --phase all --provider codex --seed 5005 --report results/experiment-005-new-live.json
```

`--phase all` runs A's implemented functionality gate, then exploratory B and C. `--provider reference` uses the disclosed scaffold without claiming a CLI interaction. Replay accepts the saved 005 lesson envelope or full report. No phase increases neuron count or starts unbounded training.

Evidence preserved in the repository:

- `docs/Experiment-005-results.json`: compact measured replay results, detailed task metrics and qualified criteria.
- `docs/Experiment-005-lesson.json`: immutable accepted lesson and original live teacher interaction, usable directly for replay.
- `docs/Experiment-005-traces.json.gz`: complete original live JSON, compressed without losing traces or snapshots (uncompressed about 134 MB).
- `docs/Experiment-005-manifest.json`: source/project/evidence SHA-256 manifest, base commit, branch and 68 matching case hashes.
- `results/experiment-005-live.json`, `results/experiment-005-replay.json`: raw local reports; the existing gitignore excludes results, so the compressed documentation artifact is the durable trace copy.

The gzip file is standard JSON after decompression with `System.IO.Compression.GZipStream` or any gzip utility. Existing Experiments 001–004, their reports and user changes remain intact.