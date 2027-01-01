# Anam

Anam is a research substrate for **programmable artificial neurons**. Each neuron is a small virtual microcontroller with its own bytecode, registers and RAM. Neurons communicate only through synapses. The project asks a narrow question: what can a network of such neurons learn *inside its own virtual hardware*, without a host-side optimizer?

Everything is plain C# on .NET 10, with no third-party runtime dependencies. Every experiment was preregistered and frozen before it ran. Its evidence is kept, including the negative results.

**Try it in your browser:** [Teach Adam](https://patrikzacek.github.io/Anam/) shows the result below with the real, frozen learner. The [Circuit Designer](https://patrikzacek.github.io/Anam/designer/) lets you wire up to eight programmable neurons, send a byte through them and replay every instruction. [Rerun the Study](https://patrikzacek.github.io/Anam/study/) runs the whole L2L-01 confirmation below in your browser and checks it byte for byte against the archived run. In [Pip's Cookie Orders](https://patrikzacek.github.io/Anam/cookies/) you teach a robot two orders once and watch him keep both: his program rewrites its own instructions while you teach, then keeps them. In [Teach Anam to Draw](https://patrikzacek.github.io/Anam/drawing/) you judge a whole picture with one word, and each light uses what it can see to decide on its own whether to change. In [Motion Lab](https://patrikzacek.github.io/Anam/motion/) you skip a robot's memory for one request and see which of its six moves comes out instead, switch two signs and find out which part of a robot has to learn again, tell two robots they missed when they didn't, or teach two joints with a single yes or no. All six run the Anam virtual machine compiled to WebAssembly; see [`playground/`](playground/).

## Main result: a neuron that learned how to learn

In study **ANAM-L2L-01**, one neuron learned on earlier tasks which of two input features tends to be informative. It stored that preference in a **single signed RAM byte** and then used it to learn new tasks faster.

| Arm (96 fresh histories, 3,072 predictions each) | Errors | 1st try | 2nd try |
|---|---:|---:|---:|
| **A**: experienced learner (keeps the learned byte) | **373** | 196 | **31** |
| **B**: same program, learned byte reset | 570 | 196 | 117 |
| **C**: strongest fixed rule found in development | 574 | 196 | 117 |

- **Arms A and B differ only in that one byte.** They start from the same checkpoint with identical bytecode. All three arms make identical first predictions on all 384 new tasks. After a single observed answer, the experienced learner already makes 31 errors where both controls make 117.
- **The analysis was registered up front.** Implementation and analysis were frozen before the confirmation run. The 96 histories had been drawn independently, and a second process replayed the run byte-for-byte.
- **Limits:**
  - When the relevant feature *changes* between old and new tasks, keeping the byte hurts. Development measured 33.6% error, against 16.2% after a reset.
  - The update rule itself was supplied by the experimenter. The neuron learned a setting within that rule, not the rule.

[Full report](research/learning-to-learn-v1/REPORT.md) · [Neuron program](research/learning-to-learn-v1/src/Anam.L2L/FeatureProgram.cs) · [Learning curves](research/learning-to-learn-v1/figures/learning-curves.svg) · [Frozen protocol](research/learning-to-learn-v1/docs/confirmation-protocol.md)

## Run it

You need the [.NET 10 SDK](https://dotnet.microsoft.com/download). No GPU, AI account or API key is required.

```sh
dotnet run --project demo/Anam.L2L.Demo -c Release
```

The demo reruns the complete frozen confirmation panel, which takes about 10 seconds. It prints the table above and checks that its output is **bit-identical** to the archived run, using SHA-256 `a06b54bd…`. Add `-- --keep out-dir` to keep the full traces and the VM instruction audit.

To see the earlier substrate experiment, run:

```sh
dotnet run --project src/Anam.Cli -c Release -- --experiment 2 --provider reference
```

This assembles programs into three neurons and wires them with synapses. It then checks training and held-out cases.

The engine regression suite takes about 40 s:

```sh
dotnet run --project tests/Anam.Tests -c Release
```

## Architecture

| Project | Role |
|---|---|
| `src/Anam.Engine` | Virtual MCU (ISA, registers, RAM), neurons, synapses, spike delivery, deterministic clock and audit |
| `src/Anam.Core` | Programmer interface: assembler, compiler, plan validation, publishing programs and topology |
| `src/Anam.Experiments` | Experiment harnesses 002–008 |
| `src/Anam.Cli` | Command-line entry point for experiments 001–002 |
| `research/learning-to-learn-v1` | Self-contained, frozen L2L study: its own engine copy, plans, runs, evidence and analysis scripts |
| `demo/Anam.L2L.Demo` | One-command rerun of the L2L confirmation (does not modify the frozen study) |
| `tests/*` | Regression suite (`Anam.Tests`) and per-study validation harnesses, which need an output directory argument |

## Research log

Each step was preregistered, run once, and reported whether it passed or failed. The failures are part of the record.

| # | Question | Outcome |
|---|---|---|
| 001–002 | Can a virtual-MCU network run code that a model writes into individual neurons? | **Pass.** Programs and synapses assembled, held-out 5/5 |
| 003A–B | Can a single neuron adapt its own bytecode after the programmer is disconnected? | **Pass**, for a supplied, bounded search |
| 004 | Is self-modification safe, and can an external teacher help? | Engineering pass. Reusing the old coefficient made results worse (36 vs 30 episodes) |
| 005 | Can learning be distributed across several neurons? | Constructing and adapting the circuit worked. **Central objective not met** |
| 006A–F | Can the network synthesize new functional instruction sequences itself? | Mixed. Public gate failed in 006C/D. 006E solved OR, AND and sealed XNOR, but not XOR |
| 007–007G | Can it synthesize joint multi-output programs from experience? | Engineering passed. **Synthesis 0/144 and 2/108**, no advantage established |
| 008A–D | Local plasticity: can sequences and context be learned through fixed local rules? | Registered criteria passed for sequence (008-B) and context (008-C2) learning. 008-D was interrupted once and then completed as v3 |
| **L2L-01** | **Can experience tune how a neuron learns new tasks?** | **Goal met**, for the registered two-feature task family (above) |

All reports are in [`docs/`](docs). The original README for experiments 001–002 is kept in [`docs/Experiments-001-002.md`](docs/Experiments-001-002.md).

## Evidence and provenance

- **Large files.** Raw traces over 1 MB (about 2.5 GB, 42 files) are not stored in this repository. [`LARGE_ARTIFACTS.tsv`](LARGE_ARTIFACTS.tsv) lists each one with its size and SHA-256. The files are assets of the [`evidence-v1` release](https://github.com/PatrikZacek/Anam/releases/tag/evidence-v1), so the hashes in the experiment manifests can still be checked. Each asset name is the repository path with `/` replaced by `__`.
- **Original history.** The reports cite commits from the original research repository, for example the L2L freeze `fc0b32a`. That history, including the 22 experiment branches, is preserved unchanged at [PatrikZacek/Anam-research-archive](https://github.com/PatrikZacek/Anam-research-archive). Two cited freeze commits, `fc0b32a` (L2L-01) and `f86627f` (008D-v3), are on no branch and contain files over GitHub's 100 MB limit. They are therefore published as `anam-freeze-commits.bundle` in the same release, and the release notes show how to fetch them into a clone of the archive.
- **Paths in evidence.** Evidence files contain absolute paths from the machine where they were recorded. They are left unedited, because editing them would invalidate their recorded hashes.

## Naming and scope

*Anam* means "soul", and *Adam* was the working name for a possible first instance. The names describe what motivated the project. They are not claims about it. Nothing here claims consciousness, general intelligence or autonomous discovery of learning rules. Each report states exactly what was and was not shown.

## License

[MIT](LICENSE)
