# Anam — Experiment 003B: Core-Synthesized Learning Policy

**Research question:** can a real external Core model write a *reusable neuron-local learning program* that continues adapting after Core freezes, including to targets it was not allowed to inspect during program synthesis?

**Narrow scope:** yes/no experimental test of Core-authored **bounded coefficient search** using one simulated neuron. This is **not** emergent policy discovery by the network, meta-learning, new topology, an artificial organism, or evidence of consciousness.

## Experimental contract

The certified 002 Core plan is three virtual neurons with a directed chain and stages:

- A: `input + 11`
- B: `input - coefficient`, initially `coefficient=4`
- C: write result to local RAM[0]

The environment changes the target coefficient without exposing it to the neuron or the Core. The modified B must compute `x + 11 - hidden_coefficient`, repeatedly receiving **one correctness bit only**. The external Core synthesizes the **entire stage-B learning assembly**, compiled to Anam bytecode. Each VM event begins at byte 0 with registers reset; the neuron may persist RAM and rewrite ONLY one `CONST` immediate via `POKE`. The initial program runs with coefficient 4, no other stage is modified, and the graph stays fixed.

`LearningPolicyCompiler` requires a named `coefficient: CONST Rn 4` and permits program writes to **only that CONST immediate**, with static bytecode validation plus initial functional probes. The 3-neuron machine gets fully installed and then `Core.Freeze()` is called. From that point onward **no LLM is called**, and the environment can only provide stimuli and correctness bits.

Each coefficient has an independent, freshly initialized circuit. Training inputs are reproducible from the recorded seed; 5 held-out inputs are evaluated **without feedback** after training. A successful case must converge within 20 episodes, require nonzero self-writes, pass all 5 held-out inputs, have no VM faults, and must not change program bytes during held-out evaluation.

- **Visible development:** targets 6 (increase), 2 (decrease). The Core can receive development-only failure feedback and retry (`--attempts`).
- **Sealed evaluation:** targets 1, 9, 0, 13, 7. These are **never sent to the LLM** and **never used for a retry**. They are disclosed only in the final local report.
- **Controls:** repeat each sealed test with POKE disabled (no plasticity), and with all feedback suppressed. Neither should solve the non-initial target.

**Important:** the list of sealed coefficients is fixed in the evaluator's source code, not cryptographically hidden from the human project developer. The isolation claim concerns *what gets sent to the Core model*, and the benchmark remains narrow. Change task family and run independent seeds before asserting any broader generalization.

## Installation from Experiment 003A

Apply the 003B patch *once*, on a clean `003A` checkout (including the Ollama Work changes). First back up or commit your own changes:

```powershell
Set-Location D:\02_DEV\GIT\Anam
git status
git apply --check "$HOME\Downloads\Anam-Experiment-003B.patch"
git apply "$HOME\Downloads\Anam-Experiment-003B.patch"
dotnet build
dotnet run --project tests/Anam.Tests
```

If `--check` fails, do **not** apply by force. Existing Experiment 001, 002, and 003A CLI paths remain available; `003B` is selected with `--experiment 3 --phase b`.

## Run: non-AI infrastructure control

```powershell
dotnet run --project src/Anam.Cli -- --experiment 3 --phase b --provider reference --plan results/ollama-run.json --report results/adam-003b-reference.json
```

The `reference` provider is an explicit, preauthored search routine. A PASS here proves only the virtual ISA/evaluator infrastructure works. **It does not count as Core synthesis.**

## Run: real Core-generated learning policy on local Ollama

Assumes the Ollama server is running on `127.0.0.1:11434`, with installed `qwen2.5-coder:7b`, and the original successful Experiment 002 report exists at `results/ollama-run.json`.

```powershell
Set-Location D:\02_DEV\GIT\Anam
dotnet run --project src/Anam.Cli -- --experiment 3 --phase b --provider llm --plan results/ollama-run.json --model qwen2.5-coder:7b --endpoint http://127.0.0.1:11434/v1/chat/completions --attempts 3 --seed 3003 --report results/adam-003b.json
```

The `--plan` file replays **only the successful seed circuit from 002**; it does **not** provide any learning script. The learning script in `--provider llm` is authored by the real model, and all attempts are recorded. For fresh 002 synthesis instead of replay, omit `--plan`.

A FAIL is a legitimate result: the 7B model may emit invalid ISA, choose an ineffective search strategy, or fail the sealed tests. The accepted assembly is included in the report for auditing. The sealed score must not be used to regenerate a new candidate within the same run.

## Verification notes

The reference learner uses explicit finite enumeration over coefficients 0..15; this is deliberate. It can demonstrate that the VM can adapt under both directions of change while the host does not provide correct coefficients. That is *local search with a program authored before freeze*, not the network creating a new learning rule itself.

The step after 003B is a much harder **003C**, if warranted: more than one independently editable neuron, unknown task families, learned rules transferred across tasks, and graph-level plasticity. Define a pre-registered metric that distinguishes transfer from repeated brute-force search. Do not infer emergent intelligence from a 003B PASS.

## Environment constraints and testing limits

Requires an installed .NET SDK matching the project target framework (the standalone ZIP targets **net8.0**; some local Work revisions may target **net10.0**), and no additional NuGet packages. All simulators run locally. Neural VMs have no host file/network access; model proposals only go through the bounded assembler and verifier. Ollama is optional for fixture tests, required for model-generated policies. Reports and model credentials are not committed to Git (`results/` is ignored). Using a new learning-policy model with a cloud endpoint is supported via the same `--model`, `--endpoint`, and environment API key settings.
