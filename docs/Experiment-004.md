# ANAM Experiment 004 — Safe self-modification and a bounded Codex teacher pilot

Research date: 2026-11-05 (Europe/Prague). Branch: `experiment/004-learning-to-learn`.

## Findings

004A establishes tested virtual hardware for replacing instruction sequences and recruiting a local unused neuron. 004B establishes a working, ChatGPT-authenticated teacher interface and demonstrates post-freeze **coefficient search** in two task families. It does **not** establish learned learning strategies, autonomous synthesis of a new algorithm, or meta-learning.

The live teacher supplied cyclic enumeration of coefficients 0..7. The VM executed that externally authored algorithm independently after teacher shutdown. Retaining the previous coefficient made the measured sequence **worse overall: 36 episodes versus 30 with fresh programs**. No benchmark or teacher program was repaired in response to sealed results.

| Acceptance dimension | Evidence | Conclusion |
|---|---|---|
| Virtual hardware correctness | 48 passing executable tests, including 31 preserved legacy tests; 5/5 short hardware probes | Validated within the tested bounded ISA, not a formal proof |
| Successful self-modification | 004A replaces an ADD opcode with SUB, builds instruction sequences from RAM, rejects invalid candidates, and recruits/delegates; 004B has 24 neuron-executed POKE changes in fresh sealed cases | Demonstrated, with different provenance in A and B |
| Autonomous task adaptation | Full condition solves 6/6 sealed instances; four controls solve 0/6 | Demonstrated for a teacher-authored finite coefficient search |
| Generalization | Full condition scores 48/48 disjoint held-out inputs after adapting to generated task instances | Narrow within-family evidence; decision holdouts are weak |
| Transfer of learning strategies | Retained state takes 36 episodes; fresh state takes 30; separate programs are used for the two families | No evidence of strategy transfer or meta-learning |

## Repository review and preservation

The initial checkout was `master`, with uncommitted 003B source, documentation and CLI/test wiring. All 31 baseline tests passed before edits. Existing 003B files and previous reports were preserved. The saved `adam-003b-reference.json` identifies its policy as `reference-search-fixture (NOT AI)`; its success is not evidence of a successful real-LLM 003B run.

The new branch retains the user's changes. No commits, stashes, resets, model downloads, Ollama launches, CUDA workloads or GPU configuration changes were performed. The solution gained `Anam.Experiments`; `dotnet sln add` also generated solution configurations. A proposed reconstruction of the solution file was rejected by automatic approval review, so the existing solution file was retained.

Architecture:

- `Anam.Engine`: bounded ISA, local code buffers, virtual links/recruitment, audit records and snapshots.
- `Anam.Core`: versioned teacher exchange, response validation, bounded Codex subprocess and irreversible teacher freeze.
- `Anam.Experiments`: 004A hardware probes, 004B curriculum, controls, task generation and measurements.
- `Anam.Cli`: explicit phase/provider selection, low priority, cancellation and JSON export.
- `Anam.Tests`: legacy tests plus adversarial hardware, teacher-boundary and controller tests. Tests do not call a model.

## 004A hardware contract

Existing opcodes retain their values. Generalized editing is opt-in. The initial experiment has 1,000 virtual neurons; recruitment/link instructions address byte IDs 0..254, with 255 reserved for allocation failure. The local radius is eight. Recruitment selects the first blank, unconnected neighbor in deterministic ID order and cannot overwrite an occupied neuron.

| Assembly | Virtual operation |
|---|---|
| `BEGIN` | Clone active code into one private candidate buffer |
| `PATCH address Rn` | Replace any candidate byte; numeric address is 16-bit; a label denotes the opcode address |
| `STAGE Rn` | Construct a candidate from the RAM prefix of length Rn, 1..255 bytes |
| `TRIAL Rin Rout Rstatus` | Verify and execute candidate in fresh scratch RAM; return RAM[0] and execution-validity status |
| `COMMIT Rn` | Validate candidate and atomically replace active code; end this activation; new code starts on the next event |
| `ABORT` | Discard candidate without changing active code |
| `SAVE` / `RESTORE Rn` | Save one reusable code structure / restore it atomically and end activation |
| `RECRUIT Rn` | Install valid candidate into a blank local neuron; return ID or 255 |
| `LINK Rtarget Rstrength` | Create/set a local outgoing synapse; 0 removes an existing link, 255 gives unit strength |

`PEEK` and `POKE` retain their earlier semantics: a label addresses the immediate operand of a CONST, unlike PATCH labels. Programs can inspect their own bytecode, use normal spikes to request cooperation, construct another neuron's code through their own RAM operations, and delegate through a link.

Candidate validation rejects unknown opcodes, invalid registers, truncated instructions, invalid POKE/PEEK references, and branches into operands or outside code. Invalid commits preserve the active program and discard the candidate. An activation fault also discards the candidate. Rollback concerns the candidate program; RAM writes and earlier completed virtual operations are not rolled back as a whole activation.

TRIAL shares the remaining instruction budget with its caller. It has no generalized-editing capabilities, no POKE authority and no real outgoing communication. Nested trials cannot recurse. Trial success means valid execution, **not** correctness on a task. Only the environment supplies reward. Registers reset on each event; RAM persists. COMMIT/RESTORE terminate the event, so their register result does not persist into the next event; the audit ledger records their outcome.

No ISA opcode invokes host code, filesystem, network, credentials, native pointers or OS APIs. This is a deliberately limited bytecode interpreter, not a native-code execution service.

### Measured hardware probes

| Probe | Observation | VM instructions | Faults |
|---|---|---:|---:|
| Opcode replacement | Input 10 gives 13, then 7 after ADD→SUB; one actual code change | 16 | 0 |
| Frozen programs | Same inputs give 13,13; zero code changes | 16 | 0 |
| Invalid candidate rollback | Illegal opcode rejected; outputs remain 13,13 | 16 | 0 |
| Explicit discard | Candidate abandoned; outputs remain 13,13 | 18 | 0 |
| Construct, trial, recruit, delegate | Scratch result 12; valid=1; recruited neuron computes 12; two active/programmed neurons and one new synapse | 45 | 0 |

The measured hardware run used 31.25 ms of host CPU time and a 34,324,480-byte process peak working set. These are process measurements, not per-neuron hardware estimates. Additional tests cover RAM-built replacement, scratch isolation, branch invalidity, out-of-range writes, instruction/queue/audit limits, allocation exhaustion, synapse removal, saved-code restoration, cancellation and deterministic traces.

## 004B teacher boundary

The installed CLI was `codex-cli 0.166.0-alpha.6`. `codex login status` confirmed **Logged in using ChatGPT** in the normal development shell. The restricted shell could not resolve a home directory; no credentials were printed or copied. A first preflight used an unsupported placement of `--ignore-user-config`; it failed before inference and its report was retained separately. After fixing that invocation, exactly one live teaching interaction completed.

The adapter uses `codex exec`, stdin, `--output-schema`, JSON event output, `--ephemeral`, a read-only sandbox and a fresh temporary working directory. It ignores user configuration for exec, selects the OpenAI provider, forces ChatGPT login, disables shell-tool/web search configuration, strips API-key variables and rejects lessons whose event stream reports command, MCP, web-search or file-change operations. It never falls back to Ollama or API-key billing. Each interaction records its ID, phase, UTC start, prompt, exact response, events, diagnostics and acceptance result. Future runs also log CLI version automatically.

The structured response has protocol `anam-teacher-v1`, exactly one arithmetic and one decision demonstration, explanatory text and a strategy. Unknown JSON properties, unsupported protocols, wrong families, oversized text and invalid virtual assembly are rejected before installation. Explanation/strategy prose is retained for humans; neurons receive compiled virtual programs, not natural-language reasoning.

The one-shot teacher object freezes irreversibly after its attempt. The subprocess has exited before sealed tasks are generated. The prompt contains family definitions, the public development tasks and the permitted parameter range, but no sealed seed or selected task instances. There are no post-sealed teacher calls or retries. Offline replay takes the saved lesson without launching Codex.

Official documentation confirms [saved authentication and schema-constrained non-interactive execution](https://learn.chatgpt.com/docs/non-interactive-mode) and [ChatGPT subscription authentication and forced login method](https://learn.chatgpt.com/docs/auth). CLI defaults may change; exact reproduction uses the saved lesson, not a claim that a future model will generate identical text. The pilot did not pin a model name.

## Curriculum and controls

The live lesson implements `x+k mod 256` and the unsigned decision `x>k`. In both programs a CONST operand initially stores k=0. Failure feedback makes the neuron execute PEEK, increment modulo eight, and POKE. Success feedback preserves the coefficient. The host never chooses the next coefficient or edits a solution after freeze.

- **A:** install the teacher's demonstrations and evaluate public k=0 tasks.
- **B:** move each demonstration to public k=1; provide one correctness bit per training batch. The extra teacher-hint budget is zero, an intentional reduction of assistance.
- **C:** after teacher freeze, generate three distinct target instances per family from 2..7 using seed 4004. Each trial starts from a fresh copy of the teacher demonstration, except the blank no-teacher control.
- **D:** evaluate the same ordered instances while retaining program/RAM state within each family. Compare against the corresponding fresh C trials. The two families have independent learners; no host-side code transfer between families occurs.

Every condition uses the same targets, input order and maximum budgets. Training uses all byte inputs 0..15; one reward bit says whether the entire batch was correct. At most 16 episodes are allowed, with early stopping on a correct batch. Holdout uses disjoint inputs 32..39 with no feedback. Code changes during holdout are recorded and disqualify the CLI's adapted-task count.

Controls are frozen programs/synapses with feedback; adaptive programs without feedback; blank programs without teacher; teacher-generated programs without autonomous adaptation or feedback; and the full condition. Frozen programs also suppress implicit decay, reinforcement and forgetting. The no-teacher control is intentionally blank, so its failure only establishes dependence on initial programming—not superiority to a different preauthored learner. The two frozen controls have equivalent expressiveness here, though their feedback schedules differ.

### Fresh sealed cases

| Condition | Adapted tasks | Holdout outputs correct | Neuron code changes | VM instructions |
|---|---:|---:|---:|---:|
| Frozen programs | 0/6 | 24/48 | 0 | 12,240 |
| No feedback | 0/6 | 24/48 | 0 | 11,088 |
| No teacher | 0/6 | 0/48 | 0 | 0 |
| Teacher only | 0/6 | 24/48 | 0 | 11,088 |
| Full | 6/6 | 48/48 | 24 | 4,014 |

All recorded pilot tasks had zero VM faults. In this pilot the full learner activated/programmed only one of the 1,000 available neurons and made no synapse changes or generalized candidate trials. The new generalized hardware is demonstrated by 004A, **not by this live lesson**. Valid/invalid candidate metrics in 004B are zero because the teacher chose legacy POKE search.

The decision holdout is weak: every input 32..39 exceeds every candidate threshold. Thus an unadapted threshold program also gets 8/8 holdout outputs correct. This explains the controls' 24/48 scores. The training-domain result distinguishes thresholds, but the holdout cannot support a strong threshold-generalization claim. This weakness was reported without changing the benchmark after observing results.

### Retained-state comparison

| Family / target order | Fresh episodes | Retained episodes |
|---|---|---|
| Arithmetic: 5,4,2 | 6,5,3 | 6,8,7 |
| Decision: 6,3,4 | 7,4,5 | 7,6,2 |
| Total | 30 | 36 |

One transition is faster, but the aggregate is 20% worse. No later task is solved immediately by retaining its predecessor's state. This is a negative result for warm-start efficiency on this sequence, with one seed and no statistical generality. It provides no evidence that experience improved a learning strategy.

The live run recorded 5,640.625 ms host CPU and a 56,438,784-byte process peak working set. Final-instrumentation replay recorded 4,531.25 ms and 89,108,480 bytes. These figures exclude the separate teacher child process; that process is monitored independently, not included in reported VM-process CPU. Offline replay exactly matched live task identity, convergence, episode counts, holdout scores, self-modification counts, VM instructions and faults across all 64 task evaluations. Timing and process memory are intentionally not deterministic.

## Resource bounds and cancellation

004 uses 1,000 neurons, 512 active code bytes per neuron, one bounded candidate and one saved-code slot, 256 RAM bytes, 256 VM instructions/event, 128 events/run, 128 queued events, 128 synapses and 20,000 audit records/machine. Records are not silently dropped; reaching capacity stops execution. Hardware operations scan only bounded program/neuron storage. Pilot decay and automatic reinforcement are zero.

The CLI sets below-normal process priority where supported, handles Ctrl+C, and applies a 20-second 004A or 180-second 004B deadline. The evaluation phase has a 20-second deadline and checks a 512 MiB VM-process working-set ceiling and five CPU seconds/task at episode boundaries. Teacher exec has a 120-second deadline, a 1 GiB child working-set ceiling, 30 CPU seconds, and bounded stdout/stderr. Cancellation/timeout kills the teacher process tree and waits for exit. Memory/CPU monitoring is sampled, not an OS job-object hard allocation limit; deterministic VM storage and instruction limits are the primary resource bounds.

No GPU inference or GPU stress test was used. GPU temperature monitoring was optional and was not enabled; GPU temperature is therefore not claimed as measured. No global GPU settings were changed.

## Reproduction

Run from the repository in a normal shell with .NET 10 available. Existing tests are a dependency-free executable, not an xUnit `dotnet test` project.

```powershell
Set-Location D:\02_DEV\GIT\Anam
dotnet build Anam.sln -m:1
dotnet run --project tests/Anam.Tests --no-build

# 004A: no teacher/model, short CPU-only hardware probes
dotnet run --project src/Anam.Cli --no-build -- --experiment 4 --phase a --provider reference --report results/experiment-004a.json

# Exact lesson replay: no model or authentication required
dotnet run --project src/Anam.Cli --no-build -- --experiment 4 --phase b --provider replay --plan docs/Experiment-004-results.json --seed 4004 --report results/experiment-004b-reproduced.json

# Optional new bounded live experiment, explicitly requested by the person running it
codex login status
dotnet run --project src/Anam.Cli --no-build -- --experiment 4 --phase b --provider codex --seed 4004 --report results/experiment-004b-new-live.json
```

Use Ctrl+C to cancel. Authentication failure produces a blocked JSON report with no provider fallback. A completed run's exit code means the experiment finished, not that adaptation or meta-learning succeeded. Future live runs may produce invalid or unsuccessful lessons; those are valid experimental outcomes.

## Evidence files and remaining limits

- `docs/Experiment-004-results.json`: compact measured results, saved lesson/teacher provenance, source/result SHA-256 manifests and claim classifications. Suitable as an offline replay input.
- `results/experiment-004a.json`: final hardware probe traces and snapshots.
- `results/experiment-004b-live.json`: original live evidence, including the exact teacher interaction and task traces.
- `results/experiment-004b-replay.json`: final-instrumentation offline replay, with sparse full-state snapshots, holdout inputs/outputs and exact mutation origins.
- `results/experiment-004b-preflight-failure.json`: preserved invocation failure before inference.

The existing `.gitignore` excludes `results/`; the compact documentation artifact preserves the lesson and measured summary in the source tree. Snapshots contain nondefault neuron RAM/code/buffers, topology, event queue, counters and limits; replay reconstructs from lesson and seed, rather than restoring arbitrary snapshots. Cancellation preserves completed task records and the failure reason; a partially interrupted task is not included as a completed result.

Broader distributed learning, stateful/composed task families, evolution of the learning algorithm, useful autonomous topology changes, and transferable learning efficiency remain unestablished. The implemented pilot intentionally does not claim those milestones from a coefficient-search success.
