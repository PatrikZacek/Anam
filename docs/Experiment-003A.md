# Anam — Experiment 003A — neuron-local bytecode adaptation

**Scope:** a minimal *plasticity* experiment, **not** autonomous discovery of learning rules, meta-learning, or consciousness. It reuses a genuine three-neuron Core plan from Experiment 002 and installs an **explicitly preauthored** 1-bit-feedback adaptation microprogram on the intermediate neuron. Its behavior executes wholly inside the virtual MCU. After installing the circuit the Core programming port is permanently frozen. The environment can only send data spikes and one correctness bit; it cannot install code, choose a new coefficient, or rewire the graph.

The 002 circuit initially computes `x + 11 - 4 = x + 7`. Without telling the neuron the replacement formula, the test environment changes the desired output to `x + 5`. When an output is wrong, the intermediate neuron executes `PEEK -> ADD 1 -> POKE` to alter the immediate operand of its own `CONST`. The search is deliberately primitive, incrementing one candidate at a time; for this benchmark the coefficient should change from `4` to `6`. Three consecutive correct training trials are required, then five distinct held-out inputs are tested **without any feedback**. The two controls rerun a new identical network with either (a) disabled self-modification or (b) no feedback; both must fail the new target.

New, bounded virtual ISA instructions: `KIND Rn` (0=data, 1=feedback); `PEEK Rn LABEL` (read one byte of the local program); `POKE LABEL Rn` (write **only** a `CONST` immediate). A bytecode verifier rejects writes to opcode bytes, registers, branch targets and all out-of-range addresses. The program is still capped by virtual memory and an instruction/event budget.

**Preferred offline replay of the real Qwen-generated Core plan (no Ollama call):**

```powershell
Set-Location D:\02_DEV\GIT\Anam
dotnet run --project src/Anam.Cli -- --experiment 3 --provider replay --plan results/ollama-run.json --neurons 1000 --report results/adam-003.json
```

**Bootstrap from Ollama, then freeze Core and run the local-only learning test:**

```powershell
$env:ANAM_LLM_MODEL = 'qwen2.5-coder:7b'
$env:ANAM_LLM_ENDPOINT = 'http://127.0.0.1:11434/v1/chat/completions'
dotnet run --project src/Anam.Cli -- --experiment 3 --provider llm --neurons 1000 --report results/adam-003-live.json
```

**No model required (clearly labeled non-AI reference fixture):**

```powershell
dotnet run --project src/Anam.Cli -- --experiment 3 --provider reference --neurons 1000 --report results/reference-003.json
# All tests, including regressions for 001/002:
dotnet run --project tests/Anam.Tests
```

A complete report records the original Core plan, the explicitly seeded learning microprogram, a per-episode trace, Core frozen status, virtual instruction and program-write counters, the held-out score, and paired no-plasticity/no-feedback controls. `003A` only accepts a canonical five-instruction Core-produced Stage B; any other correct 002 implementation is rejected with an explicit diagnostic rather than silently rewritten. There is **no emergent creation of the learning algorithm** and **no learned synaptic topology** in this phase. More general mutation, local neuron-to-neuron code transfer, topology changes and true meta-learning require later experiments.
