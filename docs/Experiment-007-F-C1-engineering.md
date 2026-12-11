# Experiment 007-F-C1 engineering record

Engineering implementation is opt-in on `experiment/007fc-astrocyte-integration`, created from `experiment/007fb-generator-comparison`. Existing tracked and untracked work was preserved. No historical source, frozen result, manifest or scientific trace was rewritten. See results.json for the final gate status and measured resources; the manifest records delivered hashes.

The implementation adds local `GlialDomain` cells, a permitted-input contract, identity-bound signals, bounded transition records, an opt-in session/checkpoint adapter, a versioned FA-derived VM policy, endpoint-aware retention and shared whole-endpoint VM construction. It keeps eight neurons, 256-byte neuron RAM, the ISA, sensory edges, trial isolation and transaction contracts unchanged.

The engineering fixture uses explicit neutral MOV fragments and declared aggregate rewards. It does not use a half-adder witness, held-out table or target-specific opcode ranking. Two cells receive separate conditional traces; the VM retains archive births 1 and 2 when both are protected, builds tokens `[1,0,0,2,0,0]`, and stages the exact independently decoded bytes. Clearing advice evicts birth 1 and changes the child to `[3,0,0,2,0,0]`. This demonstrates causal retention and VM construction, not autonomous synthesis.

Validation covers locality rejection, missing outputs, no attribution for simultaneous endpoint changes, sparse-feedback failure, deterministic eligibility decay and hard expiry, stale identity rejection, shared-record protection, full-archive refusal, deterministic redirected eviction, current-candidate admission, same-input reference enforcement, exact cell/session checkpoint continuation, independent transition reconstruction, the private-label counterfactual, all three retention policies, and editing/recombination/feedback controls. B and D execute 256 complete attempts per policy with identical VM state and audit despite D's 512 regulatory updates. A reproduces the unchanged historical policy. Actual C cells are exercised both in the causal neutral fixture and in integrated no-feedback execution.

The final validation script also runs every existing 001–007-E regression entry point in its own process, the frozen 007-F-B label-free preflight, and the complete frozen 007-F-A engineering coverage tool. The historical coverage census and compressed trace must match exactly. The final coverage JSON also contains postprocessing-only `ComparisonConvention` and `Differences` fields, absent from the raw coverage-tool output; comparing raw and postprocessed files byte-for-byte is therefore inappropriate. Their frozen artifact hashes are still checked.

Preimplementation checks included 007-E/FA/FB manifest validation, existing regression execution, isolated 006F execution, 007-D replay assertions, 007-E engineering and the frozen FB preflight. Older standalone 006E/006F/007-D source verifiers refer to source versions extended by later historical experiments. Current frozen manifests and their preserved-evidence chains are checked instead; historical preimage metadata is not mistaken for the current file hash. Full historical scientific matrices were not relaunched. Existing scientific artifacts remain preserved; the new work is engineering only.

## Reproduction

Run from the repository root with .NET 10 and Node.js. Use a fresh output directory each time; writers refuse to overwrite evidence.

```powershell
node scripts/verify-experiment007fc1.cjs results/007fc1-reproduction
```

The script builds test projects through `ProjectReference`; no source files are linked from outside the repository. It verifies historical hashes, executes historical regressions and coverage, then runs C1 twice in independent processes and compares compressed traces exactly.

For a focused neutral engineering run:

```powershell
dotnet run --project tests/Anam.Glial.Tests -- results/007fc1-neutral-fresh
dotnet tests/Anam.Glial.Tests/bin/Debug/net10.0/Anam.Glial.Tests.dll results/007fc1-neutral-replay-fresh
Get-FileHash results/007fc1-neutral-fresh/traces.json.gz,results/007fc1-neutral-replay-fresh/traces.json.gz
```

Historical tests are isolated by `tests/Anam.HistoricalReplay`; the original test runner is unchanged. The existing combined suite exceeded its 512 MiB working-set guard in 006F, and a 256 MiB CLR heap retry exhausted memory during 006E serialization. Isolated 006F initially passed but also reproduced the working-set failure on another default-GC run. The final harness runs that group with `DOTNET_GCHeapHardLimit=0x18000000` (384 MiB) and `DOTNET_GCConserveMemory=9`, retaining the original process-memory limit and all assertions. These are runtime controls for regression evidence, not modified learner resources or changed historical results. Initial diagnostic failures remain in their original result directories.

The default solution and old project files are preserved. New tests are run through their explicit project paths. All new production and test source resides under the solution tree.

## Scope and interpretation

Cell constants were fixed using neutral mechanics, not tuned against half-adder outcomes. The original generator is reused without edits. No Ollama, GPU, paid API or external generation service was launched. No C2, additional target-solving benchmark or new sealed evaluation was run. Historical fixture executions are regression checks, not new scientific samples.

There is no claim that local conditional credit identifies a correct component, that cell activity alone can recover a zero-signal fragment, or that a successful fixture predicts a synthesis advantage. Both positive and null mechanisms are recorded. Biological fidelity, cross-task learning, meta-learning and topology discovery are outside C1.

Scientific statuses remain: `GLIAL_SYNTHESIS_ADVANTAGE=NOT_RUN`, `CROSS_TASK_LEARNING_ADVANTAGE=NOT_RUN`, `META_LEARNING=NOT_DEMONSTRATED`, `AUTONOMOUS_TOPOLOGY_DISCOVERY=NOT_TESTED`.
