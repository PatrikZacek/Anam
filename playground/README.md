# Anam Playground

An interactive page about ANAM-L2L-01. A visitor teaches Adam, a small robot dog, when to sit. Then they copy him, erase one byte of experience from one copy, and watch the two copies disagree on the same card. A second rule reverses which copy wins.

Adam runs the **real, frozen learner** from [`research/learning-to-learn-v1`](../research/learning-to-learn-v1), compiled to WebAssembly. Nothing is scripted or simulated in JavaScript. Everything runs in the browser, with no backend, no account and no telemetry.

A second page, the **Circuit Designer** at [`/Anam/designer/`](https://patrikzacek.github.io/Anam/designer/), lets a visitor wire up to eight programmable neurons and send bytes through them. They can edit a program, rebuild, and replay any activation instruction by instruction, with its source lines. It opens on a three-neuron threshold circuit, and a gallery adds fan-out, an AND gate with memory and a small adaptive neuron. Visitors can also start from a blank page. They can add, name, move, duplicate and delete neurons, connect them from a panel without dragging, pan and zoom, undo and redo, and save or open a design as a file. Everything works with a mouse, a keyboard or touch.

Live site: <https://patrikzacek.github.io/Anam/> and <https://patrikzacek.github.io/Anam/designer/>.

## Run locally

You need the .NET 10 SDK. Node.js and the `wasm-tools` workload are not needed.

```powershell
powershell -ExecutionPolicy Bypass -File playground/build.ps1    # tests, publish, artifacts/site
dotnet run --project playground/tools/Serve -c Release          # http://localhost:5310/Anam/
```

`build.ps1` runs the playground tests first and stops if they fail. It also stamps the pages' own files (styles, modules and `_framework/dotnet.js`, in the site root and in `designer/`) with `?v=<content hash>`. GitHub Pages lets browsers cache every file for 10 minutes, and without the stamp a new deployment could be mixed with stale copies. The Pages workflow runs the same script. The site in `artifacts/site` is about 5 MB. It is a static folder that GitHub Pages can serve under `/Anam/`.

To run only the tests:

```powershell
dotnet run --project playground/tests/Anam.Playground.Tests -c Release
```

## Layout

| Path | Role |
|---|---|
| `src/Anam.Playground.Core` | Compiles `FeatureLearner.cs`, `FeatureProgram.cs` and the frozen engine **by linking the study's source files**. It does not copy or edit them. Adds `Adam` (one learner, with the rules for predicting and observing), `PlaygroundSession` (one Adam, or two copies from a kept checkpoint), `Trace.cs` (the bytecode decoder and the replay of recorded activations, shared by both pages) and `Circuit/` (the designer's compiler, session and examples). |
| `src/Anam.Playground.Wasm` | Thin `[JSExport]` adapters that return JSON (`PlaygroundExports`, `CircuitExports`), plus the pages in `wwwroot/`: plain HTML, CSS and ES modules, with no bundler. `trace-player.js` is the instruction player both pages use. `designer/` is the Circuit Designer and shares the root's `_framework`. |
| `tests/Anam.Playground.Tests` | A dependency-free test runner, in the same style as `tests/Anam.Tests`. |
| `tools/Serve` | A local static server that mimics GitHub Pages, including the `/Anam/` path. |
| `../.github/workflows/playground-pages.yml` | Pages deployment. It only runs when started by hand. |

The frozen study, its evidence and the CLI demo are unchanged. The repository root's `NuGet.Config` clears all package sources, so `playground/NuGet.Config` adds nuget.org back for the WebAssembly runtime pack.

## How the page stays honest

- **Explanations come from the machine.** `Adam.Predict` reads the vote bytes, the two forecasts and RAM[0] from the neuron's RAM. It restates the program's comparison (|color votes| + RAM[0] versus |shape votes|, with ties going to color). It throws an error if that comparison would pick a different action than the machine emitted.
- **Each card gets exactly one prediction.** `Observe` receives the desired action, never a correctness flag. A second prediction is refused while feedback is pending, as is copying or starting a new rule mid-card.
- **Both copies get identical input.** They see the same card and receive one shared answer, which is collected only after both predictions are visible.
- **Sessions are bounded.** A session allows 600 cards, which is far below the frozen machine's 160,000-row audit limit. When the limit is reached, *Start over* recovers.
- **The step-by-step view replays a recording.** It does not simulate. The frozen learner runs with its audit on, so for every activation it records the RAM before, the program counter, opcode and all eight registers before each instruction, and the RAM after. `NeuronTrace.Build` reads those rows, decodes each instruction from the frozen bytecode and replays only the RAM writes. It refuses to show the result unless the replayed RAM equals the machine's RAM-after byte for byte and every step follows from the one before (fall-through, jump or the branch its recorded register selects).
- **Failure is visible.** If WebAssembly fails to start, the page says so and disables live learning. The published results stay readable.

## How the Circuit Designer works

JavaScript owns the design (nodes, wires, positions, the editor) and the presentation. C# owns everything that decides an outcome. `CircuitCompiler` assembles each program with the engine's own assembler, allows a documented subset of instructions (`READ CONST MOV ADD SUB GT JZ JMP LDR STR SEND NOP HALT`) and caps each program at 512 bytes. It then maps every decoded instruction back to its source line and labels, and verifies the map against the bytecode. `CircuitSession` runs the circuit on one audited machine with eight physical neuron slots, using the same local-v1 profile as the study (256 bytes of RAM, 256 instructions per activation, a queue of 32).

- **One input is one round.** Each input gets a new, strictly increasing round number (correlation), and a deadline 256 ticks later. A receiver accepts at most one message per wire per round, so every circuit, loops included, finishes. A new input is refused while the previous round is still traveling, because it would make receivers reject the older round's arrivals. Changing which neuron receives the input touches nothing else, and is refused mid-round too.
- **The machine decides delivery.** The timeline lists exactly what the audit recorded: input scheduled, packet queued, delivered or rejected (with the reason only when the audit and the inbox rules support it), activation or fault. A lamp shows *Received 0* only when a 0 arrived. When nothing arrived it says *No delivery* and, if it still holds a value from earlier, says that too.
- **Rebuild keeps memory; reset clears it.** Rebuilding swaps programs and wires through the engine's `CreateLocalIntervention`, which keeps RAM, inboxes, clock, budgets and the recording. Surviving neurons keep their slot. A new neuron takes a slot this machine has never used, so a deleted neuron's memory can never leak into it. Rebuilding is refused while messages are traveling. *Reset execution* builds a fresh machine for the same design.
- **Editing the picture never touches the machine.** Renaming a neuron, moving it or choosing which cell to watch goes through `UpdatePresentation`. It changes only names, positions, the watched cell and the display, and only for neurons that are already built. It works mid-round and keeps RAM, the clock and the revision. Programs, wires and new neurons wait for *Rebuild*. A new neuron never reuses the id of a neuron the machine has run, so it cannot inherit that neuron's memory. Undoing a delete before rebuilding brings back the same neuron, memory included. When no clean slot is left, the rebuild is refused. The visitor can then confirm a fresh build.
- **Saved files hold designs, never state.** A file holds a version number and the title. For each neuron it holds the id, name, position, source, watched cell and display. It also holds the wires, the input neuron and the example text. It never holds RAM, the queue or the recording. `CircuitJson` reads a file into a separate design and refuses it if it has unknown fields or wrong types, is longer than 200,000 characters, or fails `CircuitSession.Validate`. Only then does it replace the visitor's circuit, after a warning if there are unsaved edits. Opening a file builds a fresh machine and sends nothing. Saving checks the other direction: a design that builds is saved only if the file opens again as the same design, and a file larger than import accepts is never produced. Letters outside ASCII are written as themselves, not as escapes. The page refuses a file over 600,000 bytes before reading it, the most UTF-8 that 200,000 characters can take, so a saved file is never refused for its size in bytes.
- **Recordings keep their code.** Every rebuild is a revision. A replay is decoded against the bytecode and source of the revision that was live when it ran, so an old activation still shows its old program after an edit.
- **Faults are shown, not hidden.** A program that loops is stopped at the instruction budget, and a sender that overfills the queue faults at the `SEND` that failed. Both appear as faulted recordings, never with a verified badge. Packets that were queued before the fault can still be stepped through and delivered, as the machine does. A fault blocks new inputs until a rebuild that actually changes a program or wire, or a reset. The registers after a faulted last step are shown as unknown when the audit cannot confirm them. Near a lifetime limit (160,000 recording rows, 8,192 deliveries, 2,000,000 instructions or 65,535 inputs) the session stops with a message and keeps its state until the visitor resets.

## Verified behavior

All of the following run against the real learner and the real VM (`Anam.Playground.Tests`, 42 tests):

- The guided lesson (red circle → Stand, blue circle → Stand) leaves RAM[0] = −1. On the second card Adam is wrong, and that mistake is what teaches him.
- The copy: A keeps −1 and B starts at 0. Both have their votes cleared, and the checkpoint is unchanged.
- Shape-rule ending: both copies stand on the red circle and get the same correction. On the red square A stands (right) and B sits (wrong). Their votes and forecasts are identical, and B's answer comes from a tie.
- Color-rule ending from the same checkpoint: the predictions are identical to the shape-rule ending, and this time B is right.
- Rewinding recreates the split exactly. A zero byte makes the copies indistinguishable. *New rule* keeps the byte, *Start over* clears everything, and *Back to one Adam* restores the pre-split learner.
- Double taps and out-of-order feedback are refused. The session limit holds.
- On 2,000 random trials, the explanation always matches the machine and RAM[0] stays within ±4.
- A card's recording holds every instruction of Adam's neuron. It ends with `SEND` of the action the machine output, then `HALT`, and the recorded count matches the machine's own count (minus the 3 instructions of the output neuron).
- The lesson after the guided blue circle contains exactly one write to RAM[0], from 0 to 255 (−1).
- At the key red square, the two copies' RAM differs only in byte 0. Their instruction paths part at a branch (`JZ R2` after `GT R2 R5 R4`): B's color and shape scores are tied, so B takes the color forecast.
- Replay verifies against the machine on 600 random cards and lessons. The decoded program covers the whole bytecode contiguously.
- Circuit Designer examples: the threshold circuit lights the lamp for 8 and 255 but not for 0 or 7, and after changing `CONST R1 7` to `6` and rebuilding it lights for 7. Fan-out delivers one input to both thresholds in the same tick (lamps 1 and 0 for 5). The AND gate answers all four pairs back to back and emits nothing on the first input of a pair. The adaptive neuron predicts 0, 1, 0 for 0, 3, 0, 2, 0 and keeps the two cues apart.
- Circuit edge cases: an A → B → A loop runs three activations and rejects one duplicate. Two `SEND`s to one neighbor queue twice but activate it once, while a second source still gets through. Eleven `SEND`s on three wires queue 32 packets, then the sender faults with the queue exhausted. An infinite loop faults at 256 instructions. A second input during a round, and a rebuild during a round, are refused. After a fault, a new input is refused until a corrective rebuild or reset, whether the queue was empty or a partial fan-out was still draining. Set as input is refused mid-round and leaves the built programs unchanged. A budget fault that ends on a register write shows that result as unknown.
- Rebuilding keeps learned RAM, and reset clears it. An old recording still shows its old source. Replacing a trained neuron gives the new one clean memory, and running out of slots is a clear refusal that changes nothing. Invalid designs (bad register, unsupported instruction, unknown label, duplicate wire, self-link, missing endpoint, nine neurons) are refused with the node and line, and the machine keeps running the last good build.
- Source maps handle comments, blank lines, standalone labels and inline labels. Every example design round-trips through JSON and replays the same events.
- Saved files: every example saves and reopens as the same design and replays the same events. A file contains only `version`, `title`, `nodes`, `edges`, `input` and `example`. Thirteen kinds of bad file are refused with a readable message. They are an empty file, a file that is not JSON, a truncated file, an array, an unknown field, missing nodes, a null neuron, a future version, a duplicate id, a bad program, a watched cell outside RAM, a missing input neuron and an oversized file. Saving a circuit whose comments are 39,500 Czech letters produces a file that reopens; one whose file would exceed the limit is refused before the page treats it as saved.
- Editing the picture (renaming, moving, choosing the watched cell) keeps RAM and the revision. It works mid-round, ignores neurons that are not built yet and refuses an invalid watched cell. Duplicated and new neurons get clean slots, and deleted neurons stay unreachable.

Checked in the browser (Chromium, desktop at 1024 px and phone at 375 px): the full guided lesson, free play with one Adam and with two copies, the confirmation dialogs, the inspector, the step-by-step player (stepping, jumping, switching copies at the same step, the "where they part" link), and no console errors. For the Circuit Designer: direct navigation and refresh at `/Anam/designer/`, the threshold first minute (send 7, *Show me*, edit, rebuild, send 7, *See why*), all four examples, an assembler error with its line marked, a looping program's fault, and the phone layout. For the editor:

- building a lamp circuit from the blank page and lighting it
- dragging a neuron, panning, undo and redo
- adding and removing wires from the panel
- new neurons placed clear of the others
- saving a file and opening it again
- refusing a broken file and a truncated file while the current circuit stays as it was
- the unsaved-edits warning
- the out-of-slots refusal, followed by a confirmed fresh build
- pinch, pan and tap on a phone-sized screen
- the guided Adam lesson, start to finish

## Known limitations

- The step-by-step view shows the last card and the last lesson of each learner. Older activations stay in the audit but are not browsable yet.
- Adam's program listing shows decoded instructions with byte addresses. The study's assembler labels are not kept in the bytecode, so jumps point to `@address`. (The Circuit Designer keeps its own source, so its listings show source lines and labels.)
- The Circuit Designer's timeline keeps the latest 300 events, and undo keeps the latest 100 edits. Undo covers the design only and never rewinds the machine. Wires are made from the neuron panel, not by dragging between neurons.
- The first visit downloads about 5 MB, because GitHub Pages serves the runtime uncompressed. Installing the `wasm-tools` workload would allow relinking and trimming further.
- Only Chromium has been tested so far. Firefox and Safari still need checking.
- Reduced motion turns off all animation. A held pose is then shown only by a change of visor color and by the text.
