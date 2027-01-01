# Anam Playground

An interactive page about ANAM-L2L-01. A visitor teaches Adam, a small robot dog, when to sit. Then they copy him, erase one byte of experience from one copy, and watch the two copies disagree on the same card. A second rule reverses which copy wins.

Adam runs the **real, frozen learner** from [`research/learning-to-learn-v1`](../research/learning-to-learn-v1), compiled to WebAssembly. Nothing is scripted or simulated in JavaScript. Everything runs in the browser, with no backend, no account and no telemetry.

A second page, the **Circuit Designer** at [`/Anam/designer/`](https://patrikzacek.github.io/Anam/designer/), lets a visitor wire up to eight programmable neurons and send bytes through them. They can edit a program, rebuild, and replay any activation instruction by instruction, with its source lines. It opens on a three-neuron threshold circuit, and a gallery adds fan-out, an AND gate with memory and a small adaptive neuron. Visitors can also start from a blank page. They can add, name, move, duplicate and delete neurons, connect them from a panel without dragging, pan and zoom, undo and redo, and save or open a design as a file. Everything works with a mouse, a keyboard or touch.

A third page, **Rerun the Study** at [`/Anam/study/`](https://patrikzacek.github.io/Anam/study/), runs the ANAM-L2L-01 experiment itself. It uses the study's registered plan, its seeded task generator, its history runner and the frozen learner, all linked unchanged. A visitor steps through one history card by card: the practice tasks, the split into the three arms, and the new tasks side by side. At the first card where A and B disagree, both decisions replay instruction by instruction. The page then runs all 96 confirmation histories in the browser, checks each summary against its archived line and the whole file against the SHA-256 the study recorded. It also reruns the 12 development histories where keeping the byte hurt, and plays a seed of the visitor's own as labeled exploration.

A fourth page, **Pip's Cookie Orders** at [`/Anam/cookies/`](https://patrikzacek.github.io/Anam/cookies/), shows a program that changes its own instructions and keeps them. Pip is one neuron running a 157-byte trusted program with two blank slots, one for each order badge. When a customer says *Wrong*, the program reads the slot of the last order with `PEEK` and rewrites it through `BEGIN`, `PATCH` and `COMMIT`: blank becomes Add, and Add becomes Take away. The visitor teaches both orders, then lets Pip serve six new customers with no feedback, and opens his book to see which bytes he wrote. Five experiments then start from the trained checkpoint on fresh machines: erase his memory, restore his original code, lock his edits, give his program to a robot that never had a lesson, and compare a robot with a single page.

A fifth page, **Teach Anam to Draw** at [`/Anam/drawing/`](https://patrikzacek.github.io/Anam/drawing/), asks a single question: *I only said the picture was wrong. How did these two lights know to do different things?* The visitor shows a picture once, then judges each whole attempt with one word. Each pixel is three neurons, an eye, a controller and a motor, and one shared relay passes the verdict to every controller. A controller remembers its target and sees its own light, so after the same *Wrong* one light tries another button while its neighbor keeps its own. A *Follow a light* panel puts that comparison on the main screen. *Inside this light* opens the recorded events, the memory and the verified instruction path. A fair comparison removes only the wires that let the controllers see, and an opt-in benchmark measures the engine.

A sixth page, **Motion Lab** at [`/Anam/motion/`](https://patrikzacek.github.io/Anam/motion/), moves a simulated four-legged body with two arms. It has three lessons. *Six Moves, Two Slots* opens a robot that finished the ANAM-040 training. Every joint neuron has room for two commands, yet the robot knows six moves. The visitor asks for move 1, skips the memory for one answer, sees move 5 come out instead, and brings move 1 back without any practice. Below, the same robot answers at four points of its training, and two machines, one with memory and one without, can be trained live from their first random commands. *Switch the Signs* opens an ANAM-039 robot that learned what two signs ask for. The visitor switches the signs, sees both hands follow the plan while the task fails, tests the two movements without the planner, and then runs 128 more practice trials to see which stored bytes change. *That Was a Hit!* replays three recorded ANAM-039b trials in which two robots hit and are told they missed, then lets the visitor report hits and misses to two robots that start with the same planner bytes. The address picks the lesson: `#moves`, `#signs` or `#feedback`.

Live site: <https://patrikzacek.github.io/Anam/>, <https://patrikzacek.github.io/Anam/designer/> , <https://patrikzacek.github.io/Anam/study/>, <https://patrikzacek.github.io/Anam/cookies/>, <https://patrikzacek.github.io/Anam/drawing/> and <https://patrikzacek.github.io/Anam/motion/>.

## Run locally

You need the .NET 10 SDK. The `wasm-tools` workload is not needed. Node.js is optional: with it on the path, the build also checks the finished site.

```powershell
powershell -ExecutionPolicy Bypass -File playground/build.ps1    # tests, publish, artifacts/site
dotnet run --project playground/tools/Serve -c Release          # http://localhost:5310/Anam/
```

`build.ps1` runs the playground tests first and stops if they fail. It also stamps the pages' own files (styles, modules and `_framework/dotnet.js`, in the site root, `designer/`, `study/`, `cookies/`, `drawing/` and `motion/`) with `?v=<content hash>`. It copies the study's two plans and two archived `histories.jsonl` files into `study/data/` byte for byte, and the data URLs carry the same stamp. GitHub Pages lets browsers cache every file for 10 minutes, and without the stamp a new deployment could be mixed with stale copies. The Pages workflow runs the same script. The site in `artifacts/site` is about 6.8 MB. It is a static folder that GitHub Pages can serve under `/Anam/`.

To run only the tests:

```powershell
dotnet run --project playground/tests/Anam.Playground.Tests -c Release
```

## Layout

| Path | Role |
|---|---|
| `src/Anam.Playground.Core` | Compiles `FeatureLearner.cs`, `FeatureProgram.cs` and the frozen engine **by linking the study's source files**. It does not copy or edit them. Adds `Adam` (one learner, with the rules for predicting and observing), `PlaygroundSession` (one Adam, or two copies from a kept checkpoint), `Trace.cs` (the bytecode decoder and the replay of recorded activations, shared by both pages) and `Circuit/` (the designer's compiler, session and examples). `Study/` reruns the study: `StudySession` loads the registered plans and archived runs, and `EvidenceWriter` replaces the study's file writer (see below). The study's `StudyPlan.cs` and `HistoryRunner.cs` are linked like the learner. `Cookies/` is Pip's bakery: `CookieProgram` builds his fixture with named labels, `CookieRobot` runs one isolated machine and classifies each verdict from its edit records, `CookieSession` is the lesson and the counter, and `CookieLab` runs the experiments. `Drawing/` is the drawing lesson: `DrawingProgram` builds the controller and motor programs from labeled source, `DrawingNetwork` installs and runs one network, `DrawingEvidence` checks and reconstructs a light's recording, `DrawingSession` is the lesson and the fair comparison, and `DrawingBenchmark` is the timed protocol. |
| `src/Anam.Playground.Wasm` | Thin `[JSExport]` adapters that return JSON (`PlaygroundExports`, `CircuitExports`, `StudyExports`, `CookieExports`, `DrawingExports`, `MotionExports`), plus the pages in `wwwroot/`: plain HTML, CSS and ES modules, with no bundler. `trace-player.js` is the instruction player both pages use. `designer/` is the Circuit Designer, `study/` is Rerun the Study, `cookies/` is Pip's Cookie Orders and `drawing/` is Teach Anam to Draw. They all share the root's `_framework`. |
| `tests/Anam.Playground.Tests` | A dependency-free test runner, in the same style as `tests/Anam.Tests`. |
| `tests/site.mjs` | Checks of the built site in Node.js: the exported WebAssembly of Motion Lab. `build.ps1` runs it if Node.js is installed. |
| `tools/Serve` | A local static server that mimics GitHub Pages, including the `/Anam/` path. |
| `tools/DrawingBench` | The opt-in drawing benchmark, with cancellation and JSON output. It is not part of the build or the tests. |
| `tools/MotionData` | Regenerates Motion Lab's recorded examples by running the training from the beginning. It is not part of the build or the tests. |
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

## How Rerun the Study stays honest

- **The study's own code runs.** `StudyPlan.cs` (the plan types and the seeded task generator) and `HistoryRunner.cs` are linked from the frozen study unchanged, next to the learner. The study's `Program.cs` is not linked, because it holds `Main` and an `EvidenceWriter` that writes gzip files. `Study/EvidenceWriter.cs` takes its place with the same three members. It counts the trace and audit rows, and for the one history on screen it keeps them in memory. The runner never reads anything back from it, so it cannot change a result.
- **The inputs are the registered files.** The page fetches `confirmation-v1.json`, `round1.json` and the two archived `histories.jsonl` files. `StudySession` refuses each unless its SHA-256 equals the hash recorded in the study's manifests, and validates each plan with `StudyPlan.Validate` before running anything.
- **Every history is compared, not trusted.** Each history's summary is serialized with the study's own JSON options and compared with its archived line. When all 96 confirmation histories are done, the concatenated file is hashed and compared with `a06b54bd…`. Partial results are labeled *n of 96* and never extrapolated. The 12 mismatched development histories run every development configuration, so their lines can be compared as a whole too.
- **The cards come from the trace, the reasons from the machine.** The card-by-card view pairs the runner's own prediction and observation rows. Each explanation restates the program's comparison from the recorded votes and byte, and the page refuses one that would pick a different forecast than the machine did. *Why* replays both activations from the learner's VM audit with the shared `TraceBuilder` and shows only verified replays.
- **A visitor's seed is exploration.** It runs the confirmation plan's configurations on a history the study never drew, and the page labels it as not part of the registered study.

## How Pip's Cookie Orders stays honest

- **The VM does every step.** Each order is three data events (badge token, number on the card, tray), each delivered through the environment port and drained before the next. The box is read from RAM[0]. Each verdict is one feedback bit. Pip never receives the expected total or an operator. Every candidate and every commit is the program's own `PEEK`, `BEGIN`, `PATCH` and `COMMIT`. The machine profile: one neuron, 256 bytes of RAM, a 512-byte cap, 128 instructions per activation, legacy events, no decay, no reinforcement and no structural plasticity. Generalized editing is on, self-modification is on only for robots that may learn, and Core is frozen after the one installation.
- **One trusted fixture.** `CookieProgram` builds the 157 bytes from named locations, and a test checks them against the brief's reference bytes. Only the two three-byte slots may ever differ from the factory program, and each must hold one of three encodings (blank, `ADD R0 R1`, `SUB R0 R1`). Anything else is refused. The Designer's instruction subset and validation are unchanged.
- **Edits come from the records.** Each verdict is classified from the machine's `begin`, `patch` and `commit` rows. The proposed copy is rebuilt from the `begin` snapshot and the patches, and it must agree with the `commit` row and with the program the machine then runs. The page tells apart an approval, a replacement, an identical write, a declined commit and an exhausted search.
- **Instruction paths are reconstructed and say so.** This profile records activations and edits but no instruction rows; those exist only under `LocalPlasticityV1`, which this lesson cannot use. The inspector re-runs the recorded program over the recorded RAM. It shows the path only if the path reproduces the instruction count, RAM afterwards and every edit row, and otherwise withholds it.
- **Teaching and service are separate.** Running the counter refuses verdicts and teaching. A miss stays a miss, and the shift reports corrections and program writes from the machine's own counter.
- **The lab never touches the visitor's Pip.** Each experiment installs the checkpoint's program (or the factory program) on fresh machines, as an owner action outside the lesson. It checks its preconditions first, for example all 256 RAM bytes against the checkpoint for the restored-code control, and withholds the comparison if a check fails. The restored-code control rebuilds RAM by replaying the last token, quantity and box through blank slots, and the page labels it as reconstructed.
- **A saved book holds no bytes.** It is the version, the fixture id, the badge assignment, the two slot states and the two approvals. Opening it rebuilds the program from the factory bytes on a fresh machine with empty memory. Unknown fields, other versions, other fixtures and unknown lines are refused.

## How Teach Anam to Draw stays honest

- **The neurons do the work.** For a board of P pixels the machine has 3P + 1 neurons: the verdict relay (0), P eyes (1 + i), P controllers (1 + P + i) and P motors (1 + 2P + i). Wires go eye → controller, controller → motor, motor → controller and relay → every controller, at a fixed strength of 1.0. An 8 × 8 board has 193 neurons and 256 wires, 16 × 16 has 769 and 1,024, and 32 × 32 has 3,073 and 4,096. Without sight only the 64, 256 or 1,024 return wires are missing. The machine profile: legacy spike delivery, fixed synapses, no structural plasticity, no self-modification, no reinforcement or decay, 256 bytes of RAM, 128 instructions per activation, 4P + 8 synapses and 2P + 8 pending events. Core is frozen after one installation in a fixed order.
- **One signal per answer.** *Show* stimulates every eye once with its pixel (1 to 4). A verdict stimulates only the relay, with 9 (Wrong) or 10 (Right), and the relay fans that one byte out. Nothing on a retry receives a score, a mask, an error count, the target again or a corrected image. Every transmitted symbol is nonzero, because legacy transmission drops zero.
- **The programs are fixtures.** The 100-byte controller is built from labeled source and checked byte for byte against the brief's reference. Its two indirect operations are `0x21` and `0x22`; the Designer's opcode allowlist is unchanged. Each motor maps a button through its own fixed permutation, from one continuous 32-bit stream seeded at 173. The table lives only in that motor's code. Eyes and the relay run `READ`, `SEND`, `HALT`.
- **Evidence comes from the machine.** Each round injects once and then advances one tick at a time until the queue drains. The page shows the machine's counters, its activation records (tick, neuron, input, instruction count, fault) and boundary snapshots of every controller's RAM[0..5] and every motor's RAM[0]. Missing deliveries are never filled in from the topology.
- **Instruction paths are reconstructed and say so.** This profile has no instruction audit, which the engine only offers under `LocalPlasticityV1` with exactly eight neurons. A bounded interpreter re-runs a light's fixed programs over its recorded inputs and starting memory. The path is shown, labeled *Reconstructed from the recording*, only if it reproduces every recorded instruction count, every delivery between the light's neurons and the memory the machine reported afterwards. Otherwise the page shows the raw evidence and names the gap. Registers are never presented as observed.
- **The fair comparison changes one thing.** Two clean machines get the same seed, picture and motor tables. One has no motor → controller wires. Both receive the same verdicts: the visitor's recorded verdicts from their latest judged lesson, or a preset of three rejections that is labeled as a replay. Eight checks run first, including identical first drawings and zero return deliveries without sight. The visitor's own machine is never touched.
- **Bounded evidence.** The audit is on for the lesson and sized for 24 rounds of the largest board. Before each round the session checks that the round, with the engine's own reservations, fits. When it would not, it refuses before anything runs and keeps the last complete drawing. Overlapping requests, a verdict for an old attempt and a second verdict on the same attempt are refused. Stepping through a recording never sends anything.

## How Motion Lab stays honest

- **The study's own machine.** `Motion/` in the core holds adapted copies of the ANAM-040 study code: the joint programs, the patient memory, the body physics and the seeded draws. `Motion/Signs/` holds the ANAM-039 planner and arm signals in the same way. `Motion/Feedback/` runs the same machine with the protected program of ANAM-039b. The changes are namespaces, a bounded cache of landings, the recorded poses, saving and restoring a machine, and the joints' own answer. They run on the frozen engine the other pages already link. None of the three studies is archived in this repository. Before release the ports were compared with the studies' records. For ANAM-040, all 442,368 trials of the 24 starts with memory, their exams and their final machine fingerprints were identical. For ANAM-039, whole lives of 6,144 trials were identical in all 24 starts of the main condition, and in starts 01 and 02 of the two conditions it is compared with. For ANAM-039b, all 96 recorded lives (24 starts, four conditions) were identical.
- **Recorded examples are whole machines.** `motion/data/` holds two starts, 01 and 08, after 3,072, 9,216 and 18,432 trials, with every cell's program and memory. A file is opened only if its SHA-256 matches the one in the code, which also covers the exams of the machine trained without memory. Each machine has to match its own SHA-256 and repeat its recorded exam. A restored machine continues exactly like one that never stopped, which a test checks for 512 trials. For Switch the Signs, `signs-01.json` and `signs-02.json` hold three machines each, after 3,072 trials. For That Was a Hit!, `feedback-01.json` and `feedback-02.json` hold two machines just before the first shown trial. The three trials are run again on opening and must give the recorded results.
- **Skipping memory changes one thing.** The same machine gets the same request. The memory's proposals are left out for that answer and the joints' stored commands are used. Nothing is learned and nothing is drawn. The page checks the machine's fingerprint after every request.
- **Skipping is not the study's comparison.** The study trained machines without memory from the beginning. Skipping it once after training was added for this page, is labeled as such, and is listed apart from the study results.
- **Switching the signs changes only the scoring.** The rule is an argument of the scoring code. The sign, the stored programs, the commands and the recorded poses are the same before and after the switch, which a test checks. Testing the moves directly sends a plan to the joints of a copy without asking the planner. After every question the robot is compared with its own fingerprint, taken before the switch or right after practice.
- **The trial log is read from the machine.** What the planner tried, kept or put back comes from its program and memory before and after each trial. A test checks every step against the rule the planner runs.
- **The shown trials follow a stated rule.** They start at the first trial where both robots hit, both planners were told they missed, neither had a change under test, and the protected one had its full allowance. The next two trials follow, whatever happens in them.
- **Your reports reach only the planners.** Both robots get the same stored bytes, reports and random candidates. The joints hear nothing. What a planner did is read from its memory before and after the report.
- **Live training is the real schedule.** Both machines start from the recorded birth bytes and use the same requests, sensing errors and random candidates. After each part both exams are compared with the recorded ones. A stopped run says it was not finished.
- **Poses come from the physics.** The body is drawn from the 21 recorded poses of each one-second attempt, with straight-line smoothing between neighbors. Hits are scored in C# from the last pose, in whole centimeters, within 7 cm on each axis.

## Verified behavior

All of the following run against the real learner and the real VM (`Anam.Playground.Tests`, 72 tests):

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
- Rerun the Study: all 96 confirmation histories reproduce their archived lines, and the rerun file's SHA-256 is `a06b54bd…`. The totals are 373, 570 and 574 errors of 3,072. By card position they are 196 for every arm first, then 31, 117 and 117, and 18, 22 and 22 at the eighth card. The strata are 179, 191 and 188 when color predicts, and 194, 379 and 386 when shape predicts. The panel takes about 2.2 s natively.
- A tampered plan or archive is refused before anything runs.
- In history 002, every new task starts with A holding the learned byte and B at 0. The three arms see the same cards and answers and make identical first predictions. At the first A/B disagreement the votes are equal and only RAM[0] differs, and both decisions, a fixed-rule decision and a practice card replay as verified.
- The 12 mismatched development histories reproduce their archived lines with error rates of 33.59%, 16.15% and 15.89%, as the development decisions report. Each opens in the card view with only the three arms' learners shown.
- A visitor's seed runs end to end, is deterministic, is not compared with anything, and switching the feature for the new tasks changes the target axis. An empty seed is refused. A plan with a lowered work ceiling stops a history with the study's registered message instead of skipping it.
- Pip's fixture: the builder reproduces the brief's 157 reference bytes, the engine's verifier accepts all nine slot combinations, and a byte changed outside the slots or an unknown slot encoding is refused. The one-page control differs from it only in three jumps.
- The guided lesson: Add 3 on 8 packs 8, then 11 after *Wrong*. In that rejection `PEEK` at 102 reads byte 55, `BEGIN` is at 131, `PATCH` at 147 and 151 writes 55 and 57, and `COMMIT` at 155 is accepted. Take away 3 on 8 packs 8, 11 and 5. Its `PEEK` is at 95 and its `PATCH`es at 136 and 140. The second rejection changes only byte 49, from 04 to 05, while byte 51 is written with the 01 it already held. There are three changed commits, and the machine counts three program writes. The program stays 157 bytes and finally differs from the factory in exactly 49, 51, 55 and 57. Every byte outside the slots is unchanged after every activation, and every activation's instruction path reconstructs.
- Both badge encodings × both lesson orders learn the same two pages. Each edit changes only its own slot, and the other page survives it.
- Each of those four trained variants serves 2 verbs × 5 numbers × 7 trays, in order and shuffled: 70/70 on the first try both times, with no feedback, no writes and byte-identical code. Take away 5 on 5 packs 0.
- The counter: the shift goes 14, 8, 11, 7, 5, 10, so 6/6 with 0 corrections and 0 edits. During the shift the highlighted page follows the last customer, and each page keeps the activation that packed its last box, so its trace survives the end of the shift. Teaching and verdicts are refused until the shift ends, and ending it erases nothing. A Pip taught only Add serves 3/6 and stays as he is.
- The lab: erased memory with learned code gives 14 and 8, after checking that all 256 bytes are zero. Original code with all 256 bytes of memory restored gives 11 and 11. A fresh unlocked Pip goes 8 then 11 after *Wrong*. A fresh locked Pip makes a candidate, the machine declines it, and he goes 8 then 8. A trained, locked Pip serves 6/6. Mia with Pip's program serves 6/6, and Mia with the factory program 0/6. A one-page robot taught the same lesson then fails Add 3 on 11 (8), while Pip's two pages give 14 and 8. Each conclusion is derived from the scores, separately from the checks: a reversed book (0/2) and a book with two Add pages (1/2) pass every check, but only the correct book (2/2) is described as knowing both orders.
- Flipping what the badges mean, with the machine unchanged, fails every order of the shift.
- An approved wrong box is kept as given and shows on the next order. After *Wrong* on Take away, the search stops with no candidate and no retry, explained as exhausted.
- Bad orders, out-of-range numbers and trays, verdicts with no box, crossed or duplicate verdicts, a second order while one waits, and ten kinds of bad saved book are refused without touching the machine. No order is ever half delivered. A saved book reopens on a fresh machine with empty memory and still knows both orders. A new day keeps the program and clears memory. A reconstruction whose RAM or instruction count disagrees with the record is withheld.
- The drawing controller: the builder reproduces the brief's 100 bytes and the engine's verifier accepts them. The listing has 33 instructions with their labels and plain readings, the branch at PC 58, the store at PC 85 and the command at PC 97.
- The motor tables from seed 173 give B2 (index 9) off, yellow, green, red and C3 (index 18) red, green, yellow, off. The network sizes are 193/256/192, 769/1,024/768 and 3,073/4,096/3,072, every neuron is programmed, Core is frozen, and the capacities are 4P + 8 synapses and 2P + 8 pending events.
- The heart with seed 173 matches 18, 34, 52 and 64 of 64 after *Show* and three *Wrong*s. B2 and C3 both want red (stored as 2). After *Show*, RAM[5] holds 1 (off) for B2 and 2 (red) for C3. One relay event reaches all 64 controllers. B2 computes 1 − 2 = 255, continues to PC 62, writes RAM[2] from 0 to 1 at PC 85 and sends button 2, then sees yellow (3). C3 computes 2 − 2 = 0, jumps to PC 88, writes nothing and sends button 1, then sees red again. Two more *Wrong*s make B2 try green, then red.
- Without sight: 18, 16, 18 and 12, with no return event delivered. The comparison reproduces both sequences from the preset and from a visitor's single *Wrong*, and all eight checks pass.
- Approving the first attempt keeps 18/64, delivers only the relay event and 64 controller events, and writes nothing. A second verdict on the lesson is refused.
- Heart, smile, heart: after the heart is learned, showing it again gives 64/64. The smile gives 29, 42, 52 and 64. The heart then returns at 64/64 on its first attempt, and all 64 lights had met their color before.
- Scale: 73, 148, 197 and 256 at 16 × 16, and 260, 519, 761 and 1,024 at 32 × 32, with the corner lights verified.
- Evidence integrity: queues drain, nothing faults, and the untouched recording verifies. A changed verdict byte, a changed instruction count, a missing motor delivery and a changed button each make the light unverified.
- Sixteen other pictures (blank, three solid colors and twelve random ones) on seeds 174 to 189 are each learned within four attempts. Editing the draft afterwards leaves the lesson's reference unchanged.
- Refusals for a verdict before *Show*, bad pictures, a bad size, stale and duplicate verdicts, bad cells, unknown recordings and comparisons, and a replay with no verdicts leave the machine as it was. A full record book stops after more than 20 shows with a refusal, not a fault, and keeps the last drawing.
- The benchmark protocol runs on its own unaudited machines. Each episode takes at most four attempts, and a redraw is 256 events in four ticks.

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

For Rerun the Study:

- direct navigation and refresh at `/Anam/study/`
- one version stamp on the page, its modules and the data files
- stepping through history 002, jumping to the first A/B disagreement, and both verified replays under *Why*
- the full 96-history panel in the browser: about 11 s at about 107 ms per history, with the page staying responsive (the longest pause between histories was 277 ms), reproduced byte for byte
- the 12 development histories reproduced, and one opened in the card view
- a seed of one's own, and an empty seed refused
- the phone layout, with the step buttons kept on screen
- navigation between all three pages, and no console errors

For Pip's Cookie Orders:

- direct navigation and refresh at `/Anam/cookies/`, with the version stamp on the page and its module
- the guided lesson with the buttons: 8, *Wrong*, the pencilled candidate, 11, *Right*; then 8, 11 and 5 on the leaf page while the moon page stays as it was, ending with 4 changed bytes
- the inspector on the leaf page: old, proposed and committed bytes, each record with its address, the same-value write to byte 51, and the verified reconstructed path
- running the counter: *Serve the rest* waits for the guess, then 6/6 with 0 corrections and 0 edits, and testing a book with only Add learned (3/6, 0, 0, and the same book back in teaching)
- all five experiments, with their checks
- Save is disabled until the resume choice is made, and a forced click leaves the saved book unchanged
- saving the book, refreshing, the deliberate choice to open it, a first order of 11 after opening it, and refusing a tampered saved book
- the phone layout at 375 px, with the two pages side by side and no horizontal scrolling
- navigation between all four pages, and no console errors

For Teach Anam to Draw:

- direct navigation and refresh at `/Anam/drawing/`, with the version stamp on the page and its module; the untouched board looks different from a board of lights that are off
- the guided lesson: *Show picture once* (18/64), the prediction (B2), three *Wrong*s (34, 52, 64) and *Right*, with the follow panel telling B2's and C3's different choices after the same verdict; verdict buttons are disabled while an explanation plays, and a triple click sends one verdict
- stepping back to an earlier round: the verdict is withheld there, and *Inside this light* shows the reconstructed path through PC 55, 58, 85 and 97
- heart again (64/64), the smile (29, 42, 52, 64) and the heart back (64/64), with the lesson history
- both comparisons (the three-rejection preset and the visitor's own verdicts) with all checks, and the light inside the machine without sight
- 16 × 16 and 32 × 32 after a confirmed fresh machine (32 × 32: 260, 519, 761, 1,024, about 180 ms per round on the page), and a reset while an explanation was still playing
- painting by keyboard (without scrolling the page) and by dragging, with a fast stroke filling every cell it crosses
- the WebAssembly benchmark at 8 × 8 and 32 × 32, with the same event, instruction, tick and attempt counts as native, and cancelling it midway
- the phone layout at 375 px, with the two boards side by side and no horizontal scrolling
- navigation between all five pages, and no console errors

For Motion Lab:

- the guided lesson with mouse, keyboard and a narrow screen: move 1 hits, skipping memory gives move 5, memory brings move 1 back
- all six requests with and without memory for start 01, and start 08 with move 4 recalled by the left arm only
- live training through all three parts for start 01, equal to the recorded exams (2, 4 and 6 moves with memory; 2, 1 and 0 without)
- stopping a run, changing the start during a run, a changed data file, a missing data file and recovery from both
- the still view for reduced motion, checked by overriding the page's media query, not with the system setting
- Switch the Signs from start to end: both signs work, both fail after the switch with every hand on plan, both movements work without the planner, and 128 live trials bring both signs back, equal to the recorded exams of all three machines
- That Was a Hit!: the three recorded trials, five false misses in a row, the other sign, the switched rule, reset and start 02
- keyboard use and the still view for reduced motion in all three lessons, the latter by overriding the media query
- start 02, leaving a lesson during training or practice, direct links to all lessons, and changed or missing files for each of them
- the phone layout at 375 px without horizontal scrolling, and the link from all five earlier pages

## Known limitations

- Motion Lab has three lessons so far. The live training of Six Moves, Two Slots runs on the main thread in short batches: about 11, 22 and 35 seconds for the three parts on a desktop. It has not been measured on a real phone.

- Rerun the Study runs on the page's main thread, one history at a time. That keeps the page responsive on a desktop. On a slow phone a history may take noticeably longer, and it has not been measured on a real phone yet.
- The card view shows the practice phase of the learner that A and B share. C's practice run is summarized, not shown card by card.
- Pip's instruction paths are reconstructed, not recorded, because this machine profile has no instruction audit. Each is shown only when it matches the recorded effects.
- Pip's saved book lives in this browser's local storage. There is no file export yet. A session in progress is lost on refresh unless it was saved.
- Reduced motion turns off the cookie animations and the pencil stroke. This was set up in CSS and in the page's timing, but not checked with the browser's reduced-motion setting.
- Teach Anam to Draw reconstructs instruction paths from the recording, because this machine profile has no instruction audit. Each path is shown only when it matches the recorded counts, deliveries and memory.
- The drawing lesson lives only in the open tab; refreshing starts a new machine. Its record book holds about 24 rounds of a 32 × 32 board (more for smaller boards) and then refuses further rounds until a fresh machine is started.
- The drawing benchmark in the page runs one repetition; the five-repetition medians come from `tools/DrawingBench`. Reduced motion turns off the playback animation; it was set up in CSS and in the page's timing, but not checked with the browser's reduced-motion setting.

- The step-by-step view shows the last card and the last lesson of each learner. Older activations stay in the audit but are not browsable yet.
- Adam's program listing shows decoded instructions with byte addresses. The study's assembler labels are not kept in the bytecode, so jumps point to `@address`. (The Circuit Designer keeps its own source, so its listings show source lines and labels.)
- The Circuit Designer's timeline keeps the latest 300 events, and undo keeps the latest 100 edits. Undo covers the design only and never rewinds the machine. Wires are made from the neuron panel, not by dragging between neurons.
- The first visit downloads about 5 MB (Rerun the Study fetches 0.5 MB of study data on top), because GitHub Pages serves the runtime uncompressed. Installing the `wasm-tools` workload would allow relinking and trimming further.
- Only Chromium has been tested so far. Firefox and Safari still need checking.
- Reduced motion turns off all animation. A held pose is then shown only by a change of visor color and by the text.
