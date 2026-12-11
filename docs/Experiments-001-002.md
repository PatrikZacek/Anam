# Anam — Experiments 001 and 002

> **Experiment 004 (2026-11-05):** Use the CPU-only commands in [the research report](docs/Experiment-004.md). The bounded teacher uses Codex with ChatGPT authentication; no Ollama or local GPU inference is permitted for this experiment. Older local-model instructions below are historical and must not be used for 004.

**Anam** (*soul*) is an experimental synthetic nervous-system architecture. **Adam** is a possible first experimental instance, not a claim of consciousness.

**Experiment 001** demonstrates virtual microcontroller execution and spike propagation. **Experiment 002** adds a separated Core programmer interface, ISA assembler and compiler, model-based program synthesis, and a testable distributed circuit task.

## Requirements

- .NET SDK 10.0 or later (projects target net10.0)
- No external NuGet packages required
- An API-compatible chat model **only** for `--provider llm`; local OpenAI-compatible servers can work without an API key

## Run

```powershell
# Legacy Experiment 001 remains available:
dotnet run --project src/Anam.Cli -- 1000

# Experiment 002: validates the virtual core pipeline using a FIXED fixture (NOT AI):
dotnet run --project src/Anam.Cli -- --experiment 2 --provider reference --neurons 1000 --report results/reference.json

# Experiment 002: call a REAL AI model to synthesize three programs and two synapses:
$env:ANAM_LLM_API_KEY = "your-key"     # Do not commit this
$env:ANAM_LLM_MODEL = "your-compatible-model"
dotnet run --project src/Anam.Cli -- --experiment 2 --provider llm --neurons 1000 --report results/model-run.json

# Or route to a LOCAL OpenAI-compatible model server (key can be omitted):
$env:ANAM_LLM_ENDPOINT = "http://localhost:11434/v1/chat/completions"
$env:ANAM_LLM_MODEL = "your-installed-model"
dotnet run --project src/Anam.Cli -- --experiment 2 --provider llm

# All 001 and 002 tests (dependency-free executable test project):
dotnet run --project tests/Anam.Tests
```

`--model MODEL`, `--endpoint URL`, `--attempts 3`, `--neurons 1000`, and `--report path` may be overridden on the command line. API key can also use `OPENAI_API_KEY`. No provider credentials are written to reports.

## What Experiment 002 actually tests

1. A Core model receives a task description and hardware limits, with **no hard-coded assembly solution** in its input.
2. The model proposes three microcontroller IDs, one assembly script for each, and two directed synapses. These are **not** written by the host in LLM mode.
3. A two-pass assembler compiles the proposed Anam ISA into bytecode. Invalid opcodes, operands, branches, IDs, graphs, and excessive program sizes are rejected.
4. A fresh `NeuralMachine` runs each script and the assembled three-neuron circuit, with bounded virtual instructions and event budgets.
5. The Core can inspect **training-only** error feedback and retry (up to `--attempts`); held-out inputs are evaluated *after* training and are **never shown to the Core or used for retries**.
6. The output reports train pass/fail, held-out score, attempts and the exact submitted program sources. The reference mode is labelled explicitly `NOT AI`.

### Current benchmark

A deliberately limited, measurable 3-node computation: **stage A adds 11**, **stage B subtracts 4**, **stage C writes the result to RAM[0]**, with each stage on a separate virtual neuron chosen by Core. Connections have unit strength so that transformations can be checked exactly. Training inputs differ from held-out inputs. The circuit cannot be passed by putting every operation in a single neuron, because the stages are tested individually.

## Limitations

- Experiment 002 **does not demonstrate autonomous learning or self-programming**. In LLM mode an external model acts as Core. In reference mode a prebuilt circuit tests only infrastructure.
- Graph layout is constrained to three neurons and one feed-forward chain to make the first synthesized task objectively testable. General graph synthesis is future work.
- Synapse formation is still directed by Core. Learning-driven synapse growth, virtual gel physics, local code editing by neurons, dynamic recruitment and meta-learning are not implemented.
- No network access is granted to virtual neurons; the assembler accepts only bounded virtual ISA. It is **not** a security boundary for running a hostile host program; run model providers and the CLI in a normal isolated dev environment.
- Held-out tests are not independent scientific benchmarks or proof of generalization beyond this simple arithmetic task.
- Any particular model may fail to synthesize valid assembly; that's a valid Experiment 002 result, and feedback is preserved.

## Repository layout

```text
src/Anam.Engine    Event-driven virtual MCU engine, ISA, assembler, bytecode verification
src/Anam.Core      Core contracts, real LLM adapter, non-AI fixture, experiment evaluator
src/Anam.Cli       Experiment 001/002 command-line entry points
 tests/Anam.Tests   Deterministic tests and LLM adapter fixture tests (no external network)
```

## Development next step

Experiment 003 will explore whether neurons can propose or modify their own programs *without asking Core to write them*. This must be measured against a frozen-Core baseline and cannot be inferred from Experiment 002 success.

## Local Ollama profile (Windows / RTX 3060 12 GB)

Ollama is installed in `D:\02_DEV\Ollama`; models are stored in `D:\02_DEV\Ollama\models` via the user-level `OLLAMA_MODELS` variable. Restart existing terminals to refresh PATH. To download the coding model:

```powershell
ollama pull qwen2.5-coder:7b
Set-Location D:\02_DEV\GIT\Anam
powershell -NoProfile -ExecutionPolicy RemoteSigned -File .\scripts\Run-Local.ps1
```

The launcher explicitly selects `--experiment 2 --provider llm`, the local endpoint
`http://127.0.0.1:11434/v1/chat/completions`, and `qwen2.5-coder:7b` (Q4_K_M,
about 4.7 GB). This leaves GPU headroom for context and desktop applications on
this machine. It temporarily removes both API-key variables from the child
process and restores them afterwards. No API key or cloud credit is required.
The existing `ICoreProgrammer` and OpenAI-compatible adapter are reused. The CLI
HTTP timeout is five minutes to accommodate loading a local model.

The report is written to `results/ollama-run.json` (ignored by Git). Override
`-Model`, `-Attempts`, `-Neurons`, or `-Report` when needed. The server must be
running: start the installed Ollama app, or run `ollama serve` in a separate
terminal if it is stopped. Do not launch a second server when one is already running.

To switch back to a cloud provider, use the CLI directly with the cloud endpoint
and model. Set `ANAM_LLM_API_KEY` privately in your shell, then run:

```powershell
dotnet run --project src/Anam.Cli -- --experiment 2 --provider llm --endpoint https://api.openai.com/v1/chat/completions --model YOUR_CLOUD_MODEL --report results/cloud-run.json
```

The local launcher does not change persisted cloud configuration. Model-generated
reports are distinct from the `reference` fixture; unit tests using a fake HTTP
handler are not evidence of AI generation.

### Verified on 2026-11-04

- Windows hardware: 32 GB RAM, NVIDIA RTX 3060 12 GB, driver 610.88.
- Ollama 0.40.14, model `qwen2.5-coder:7b`, digest prefix `dae161e27b0e`.
- API listens on `127.0.0.1:11434`; keyless chat-completions probe returned `LOCAL_OK`.
- `ollama ps`: 100% GPU, 4096-token context, approximately 4.8 GB model allocation.
- SDK 10.0.302: solution build passed with zero warnings/errors; all 16 executable tests passed.
- Actual LLM experiment: first attempt passed training and all 5 held-out cases;
  exact generated assembly and connections are in `results/ollama-run.json`.
- Two initial runs failed (operand count / missing program termination); these are preserved
  in `results/ollama-first-failed.json` and `results/ollama-second-failed.json`.
  The final adapter explains ISA operand semantics and termination explicitly, and
  requests JSON with temperature 0 on loopback endpoints. No solved circuit was added
  to the prompt. Cloud requests retain their original sampling/format payload.

These are results for the small Experiment 002 benchmark, not evidence of general
self-programming. The offline fixture-based tests and actual model run are separate.


## Experiment 005

The bounded distributed-learning pilot, reproducible evidence, limitations and CLI commands are in [docs/Experiment-005.md](docs/Experiment-005.md). It demonstrates VM-native template construction and distributed threshold adaptation, but does not establish novel algorithm synthesis or learning-strategy transfer; retained state regresses.

```powershell
dotnet run --project src/Anam.Cli -- --experiment 5 --phase all --provider replay --plan docs/Experiment-005-lesson.json --seed 5005 --report results/experiment-005.json
```