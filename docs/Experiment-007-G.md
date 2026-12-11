# Experiment 007-G — active local credit and protected component synthesis

Completed 108/108 registered cases: 72 primary J/P and 36 secondary O. Each has a fresh-VM independent-process replay with an identical compressed trace: 216 executions, not 216 independent samples. Complete successful installations: 2/108. Matrix completion is not a functional PASS.

**Resource protocol violation:** the Node orchestration process recorded a 607305728 B peak (579.17 MiB), exceeding the 512 MiB assignment ceiling. The high-water mark was observed near the end of the batch; all 108 cases were already complete when the process-specific stop check ran, and no process remained to stop. Individual .NET case guards passed, but that does not excuse or exclude orchestration overhead. The original outputs are preserved, the freeze is unchanged, and no scientific cases were rerun. This is not a fully compliant confirmatory execution. The outcome table and registered calculations below are retained descriptively, with the deviation attached.

Prospective freeze commit: 9ce107f0b281909fee10d50c9c89348b1d83e7f3. Branch: experiment/007g-active-local-credit. No policy, operator probability, seed, budget, threshold or frozen analysis changed after confirmatory execution began.

| Task | J | P | O |
|---|---:|---:|---:|
| half-adder | 0/12 | 0/12 | 1/12 |
| half-subtractor | 0/12 | 0/12 | 1/12 |
| OR-XNOR | 0/12 | 0/12 | 0/12 |

| Arm | Installed | Queries | Component proposals | Endpoint/case first-perfect discoveries | Cases with both archived | Perfect identity losses | Search VM instructions | Primary CPU seconds |
|---|---:|---:|---:|---:|---:|---:|---:|---:|
| J | 0/36 | 9216 | 9180 | 9 | 0 | 0 | 48572951 | 200.14 |
| P | 0/36 | 9180 | 4572 | 2 | 0 | 0 | 31946441 | 183.14 |
| O | 2/36 | 9084 | 9048 | 9 | 2 | 0 | 48363659 | 195.45 |

Registered P−J calculation on the observed data (descriptive because of the resource deviation): paired success-rate effect 0.00 percentage points; exact two-sided 2^12 seed-cluster sign-flip p=1; registered 95% cluster bootstrap [0.00, 0.00] percentage points. All three tasks stay together within each of twelve clusters. A degenerate zero-success interval is not equivalence. O is a stronger diagnostic teacher and is excluded from this contrast; its comparisons are descriptive.

## Mechanism and interpretation

The 8,192 algebraic checks establish local identifiability under the binary-target, independent-endpoint and complete-output assumptions. Every one of 4384 valid scientific P pairs matched independent private local correctness exactly. O's 8688 valid local proposals also matched the private audit. A valid zero is distinct from an incomplete/invalid pair. Partial local scores can be useful improvement and are not labeled false reward.

The table separates discovery, preservation, complementary availability and complete installation. A missing perfect component is a proposal/budget bottleneck; retention cannot preserve an unseen component. P/O perfect identities, when observed, were never lost. Full synthesis is counted only after a fresh joint validation, an atomic two-program commit and detached held-out 16/16. Probe successes, local perfection and private uninstalled programs are excluded. Detailed per-endpoint trajectories, query IDs, hashes, raw rewards and archive transitions are in the analysis and traces.

A separate reporting-only audit independently reconstructed 250800 generator draws, all selected operators and all completed retention decisions from the registered formulas. RAM[152] stores the nominal sampled operator; the empty-slot forced restart is reconstructed from occupancy. This clarification changes no learner behavior or frozen inference. Construction writes reconstruct every staged byte, including the constants.

P obtains a more informative signal by spending two actively chosen joint queries. It does not receive the same information for free. The decomposition into two binary outputs and the measuring constants are developer supplied; this is factorized search in a limited architecture, not autonomous discovery of decomposition or biological learning. Held-out raw inputs cover the same four logical rows, not a new truth table. The new J control is not historical C2 B; old C2 conclusions are unchanged.

For the secondary P/O comparison, 36/36 paired cases have identical candidate, validity, local-score and archive decisions throughout their common proposal prefix. This is measured, not assumed after divergent retention. Among O-only successes, 2/2 have an identical common prefix. Their proposal counts are half-adder seed 21071: P 127, O 167; half-subtractor seed 21071: P 127, O 211. This diagnoses the price of acquisition and the search opportunity it consumes; it is not evidence that O learns from the original joint signal.

## Work and censoring

| Arm | Successful cases | Mean queries to success | Mean VM instructions to success | Censored cases | Mean queries consumed when censored | Mean VM instructions when censored |
|---|---:|---:|---:|---:|---:|---:|
| J | 0 | undefined | undefined | 36 | 256.00 | 1349248.64 |
| P | 0 | undefined | undefined | 36 | 255.00 | 887401.14 |
| O | 2 | 190.00 | 982163.00 | 34 | 256.00 | 1364686.26 |

P's fully exhausted cases use 255 queries (254 probes plus final validation), leaving one unused slot. J/O exhausted cases use 256. Failures are censored at their actual stopping condition, never treated as solutions at 256. Initialization/reference measurement, invalid queries and duplicates are charged. Internal trial replays are included in work. Generation consumes charged VM activations but no evaluator query. The reporting audit identifies J's first measured reference as a subset of its candidate queries, not an additional free or double-counted query.

Primary search work: 128883051 VM instructions, including 30913172 trial instructions; detached held-out work: 27592 additional VM instructions. Trial events: 1266491; host-evaluated replay rows: 211198; learner activations: 77866. Primary case CPU 578.73 s; both executions 1158.86 s. These CPU measurements include host evaluation, construction, held-out and serialization inside case processes; outer orchestration and postrun reporting are separate overhead. Costs conditional on success are descriptive and selection-dependent; equal queries do not establish equal compute or a compute-efficiency advantage.

Peak sampled individual-case working set: 100769792 B; largest phase/post-serialization sampling interval: 387.172 ms. The 512 MiB ceiling is a sampled guard, not an OS hard limit. No individual case exceeded its 45 s limit, 8192-instruction activation, 4096-instruction trial or 1280-activation run ceiling. The orchestration process did exceed the memory ceiling and is separately flagged; its peak is not hidden behind the smaller case-process maximum.

The orchestration process performed whole-file historical hashing (including 250 MB compressed artifacts) and whole-case postrun JSON parsing in an unbounded Node heap, outside the per-case .NET watchdog. The precise allocation source of the high-water mark was not profiled, so it is not attributed exclusively to one operation. The engineering resource gate was insufficient for the full harness. Final postprocessing uses a 192 MiB Node heap plus a separate 100 ms / 512 MiB watchdog. A separate postrun verifier replaces whole-file hashing with a reusable 1 MiB buffer while checking the same expected hashes. The original frozen verifier remains unchanged. These repairs do not retroactively repair the original study. Before any future confirmatory run, bound and preflight the entire orchestration/audit path. No new study or higher limit was introduced here.

## Separate conclusions

- LOCAL_CREDIT_IDENTIFIABILITY = PASS: 8192 algebraic equalities under the registered assumptions
- VM_DERIVED_LOCAL_CREDIT_CORRECTNESS = PASS: 4384 valid P pairs audited exactly
- COMPONENT_DISCOVERY = OBSERVED
- PERFECT_COMPONENT_PRESERVATION = PASS_FOR_OBSERVED_P_O_COMPONENTS
- COMPLEMENTARY_COMPONENT_AVAILABILITY = OBSERVED
- VM_NATIVE_JOINT_SYNTHESIS = OBSERVED_IN_O
- QUERY_MATCHED_SEARCH_ADVANTAGE = NOT_DEMONSTRATED
- COMPUTE_EFFICIENCY_ADVANTAGE = NOT_ESTABLISHED: query-matched study, separately reported work
- DIRECT_LOCAL_ORACLE_DIAGNOSTIC = COMPLETED: 2/36 successful O cases; 8688 exact local audits
- HISTORICAL_PRESERVATION = PASS: original evidence and three relocated engine preimages
- RESOURCE_COMPLIANCE = FAIL_ORCHESTRATOR_MEMORY
- SCIENTIFIC_VALIDITY = RESOURCE_PROTOCOL_DEVIATION; outcomes and registered statistics retained descriptively
- GLIAL_ADVANTAGE = NOT_TESTED
- META_LEARNING = NOT_TESTED
- TOPOLOGY_DISCOVERY = NOT_TESTED

## Preservation and reproduction

32,514 engineering assertions passed in two independent processes; their probe trace hashes match. The original baseline contains 396 preserved files, and 5064 historical manifest entries verify. Three engine preimages are preserved byte-for-byte; historical source replay must use those originals, not silently substitute the new opt-in O extension. Nineteen isolated historical regression groups passed, including the documented 006F CLR settings. Old scientific matrices were hash-verified, not rerun. A separately restored source bundle was rebuilt without package sources; its neutral P trace exactly matched the frozen binary's trace. No Ollama, GPU inference, external candidate LLM or paid API was used.

The [feasibility record](Experiment-007-G-feasibility.md), [preregistration](Experiment-007-G-preregistration.md), [seed digests](Experiment-007-G-seeds.json), [freeze](Experiment-007-G-freeze.json), [results](Experiment-007-G-results.json), [analysis](Experiment-007-G-analysis.json), [compressed traces](Experiment-007-G-traces.json.gz) and [manifest](Experiment-007-G-manifest.json) are separate artifacts. The source/runtime bundle supports exact detached reproduction. The freeze commit stages only new 007-G files; pre-existing changes remain unstaged, with the actual source dependency closure preserved in the bundle.

From the repository root, use fresh output directories:

```powershell
dotnet build tests/Anam.ActiveCredit.Tests
dotnet tests/Anam.ActiveCredit.Tests/bin/Debug/net10.0/Anam.ActiveCredit.Tests.dll results/007g-preflight-new
node scripts/run-experiment007g.cjs results/007g-reproduction-new
node scripts/analyze-experiment007g.cjs results/007g-reproduction-new results/007g-audit-new
node scripts/restore-experiment007g.cjs results/007g-restored-new
node results/007g-restored-new/scripts/run-experiment007g.cjs results/007g-detached-new --detached
```

No additional glial, topology or meta-learning study was run or scheduled.
