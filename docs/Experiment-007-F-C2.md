# Experiment 007-F-C2 — Glial modulation and component preservation

432/432 registered cases completed. 0/432 installed complete circuits passed training, held-out validation and exact fresh-instance/independent-process replay. All configurations and policies failed to install a correct complete circuit. This is not evidence of equivalence.

Freeze commit: 8ee8046. Branch: experiment/007fc2-glial-learning-validation. Historical work remains unmodified. The 1855 C1 engineering assertions and independent historical trace reproduction are engineering evidence only. C2 adds matched whole-endpoint operators and two-phase scheduling to A; B/C/D retain the C1 primary rules. No post-outcome learner changes, seed replacement, budget extension or sealed transfer.

## Registered outcomes

| Configuration | Policy | Task | Solved | Restricted mean evaluations | VM instructions | Glial updates |
|---|---|---|---:|---:|---:|---:|
| A | Recency | half-adder | 0/12 | 256.00 | 12263884 | 0 |
| A | Recency | half-subtractor | 0/12 | 256.00 | 12263860 | 0 |
| A | Recency | OR+XNOR | 0/12 | 256.00 | 12263856 | 0 |
| A | Fitness | half-adder | 0/12 | 256.00 | 11531985 | 0 |
| A | Fitness | half-subtractor | 0/12 | 256.00 | 11577442 | 0 |
| A | Fitness | OR+XNOR | 0/12 | 256.00 | 11477763 | 0 |
| A | Behavior | half-adder | 0/12 | 256.00 | 11638605 | 0 |
| A | Behavior | half-subtractor | 0/12 | 256.00 | 11686779 | 0 |
| A | Behavior | OR+XNOR | 0/12 | 256.00 | 11591972 | 0 |
| B | Recency | half-adder | 0/12 | 256.00 | 12068740 | 0 |
| B | Recency | half-subtractor | 0/12 | 256.00 | 12068708 | 0 |
| B | Recency | OR+XNOR | 0/12 | 256.00 | 12068708 | 0 |
| B | Fitness | half-adder | 0/12 | 256.00 | 11575585 | 0 |
| B | Fitness | half-subtractor | 0/12 | 256.00 | 11651722 | 0 |
| B | Fitness | OR+XNOR | 0/12 | 256.00 | 11544809 | 0 |
| B | Behavior | half-adder | 0/12 | 256.00 | 11686789 | 0 |
| B | Behavior | half-subtractor | 0/12 | 256.00 | 11708963 | 0 |
| B | Behavior | OR+XNOR | 0/12 | 256.00 | 11615055 | 0 |
| C | Recency | half-adder | 0/12 | 256.00 | 12068022 | 6144 |
| C | Recency | half-subtractor | 0/12 | 256.00 | 12087735 | 6144 |
| C | Recency | OR+XNOR | 0/12 | 256.00 | 12075852 | 6144 |
| C | Fitness | half-adder | 0/12 | 256.00 | 11583246 | 6144 |
| C | Fitness | half-subtractor | 0/12 | 256.00 | 11654799 | 6144 |
| C | Fitness | OR+XNOR | 0/12 | 256.00 | 11512350 | 6144 |
| C | Behavior | half-adder | 0/12 | 256.00 | 11681072 | 6144 |
| C | Behavior | half-subtractor | 0/12 | 256.00 | 11712021 | 6144 |
| C | Behavior | OR+XNOR | 0/12 | 256.00 | 11615257 | 6144 |
| D | Recency | half-adder | 0/12 | 256.00 | 12068740 | 6144 |
| D | Recency | half-subtractor | 0/12 | 256.00 | 12068708 | 6144 |
| D | Recency | OR+XNOR | 0/12 | 256.00 | 12068708 | 6144 |
| D | Fitness | half-adder | 0/12 | 256.00 | 11575585 | 6144 |
| D | Fitness | half-subtractor | 0/12 | 256.00 | 11651722 | 6144 |
| D | Fitness | OR+XNOR | 0/12 | 256.00 | 11544809 | 6144 |
| D | Behavior | half-adder | 0/12 | 256.00 | 11686789 | 6144 |
| D | Behavior | half-subtractor | 0/12 | 256.00 | 11708963 | 6144 |
| D | Behavior | OR+XNOR | 0/12 | 256.00 | 11615055 | 6144 |

All unsuccessful cases are right-censored at 256. Raw per-case counts, censor flags, held-out results, process resources and replay costs remain in results.json. The report-audit artifact gives work distributions by configuration and twelve paired seed-level secondary differences; these are descriptive, not extra confirmatory tests. Trial instructions are included in VM totals; regulatory updates are separate host work, not equivalent-cost VM instructions.

## Components and attribution

| Configuration | Distinct correct components (sum per case) | Cases discovering any | Correct component availability summed across boundaries | Correct component losses | Cases with complementary retention | All recombinations | Correct recombinations | Conditional credit events |
|---|---:|---:|---:|---:|---:|---:|---:|---:|
| A | 33 | 27 | 177 | 18 | 0 | 6714 | 0 | 0 |
| B | 32 | 25 | 165 | 17 | 0 | 6714 | 0 | 0 |
| C | 38 | 28 | 226 | 23 | 0 | 6714 | 0 | 408 |
| D | 32 | 25 | 165 | 17 | 0 | 6714 | 0 | 470 |

Counts use private postrun classification of valid candidates on all four logical rows. They were never learner inputs. Availability counts sum correct endpoint triples present after each attempt, so both discovery opportunities and retention duration matter; they are not independent observations or a controlled estimate of lifetime conditional on the same discovery. Unsuccessful and unchanged recombinations remain in postrun-analysis.json. Two full joint records remain the only executable archive; extra protected activity is not automatically useful retention.

Archive/proposal comparisons exclude RAM advice bytes: {"B-A":{"ArchiveDivergentCases":91,"ProposalDivergentCases":91},"C-B":{"ArchiveDivergentCases":56,"ProposalDivergentCases":56},"C-D":{"ArchiveDivergentCases":56,"ProposalDivergentCases":56},"D-B":{"ArchiveDivergentCases":0,"ProposalDivergentCases":0}}. The frozen analyzer's full-RAM decision hash also includes inert advice bookkeeping. The additional read-only reporting audit makes this distinction explicit without modifying frozen outputs or adding confirmatory tests.

## Paired uncertainty

| Comparison | Solved-fraction difference | 95% seed-cluster bootstrap | Exact sign-flip p | Holm p |
|---|---:|---|---:|---:|
| B - A | 0 | 0 to 0 | 1 | 1 |
| C - B | 0 | 0 to 0 | 1 | 1 |
| C - D | 0 | 0 to 0 | 1 | 1 |
| D - B | 0 | 0 to 0 | 1 | 1 |

The twelve seed clusters, with all nine task/policy cells retained together, determine uncertainty. Exact replay repetitions are not samples. Degenerate zero-success bootstrap intervals do not establish equivalence or bound performance on other tasks. Component counts are secondary descriptive evidence; no unregistered significance claim is made.

## Resources

Primary VM instructions: 424264658; included trial instructions: 125221316; host glial updates: 110592. Primary CPU: 1957.313 seconds; CPU across all four executions per case: 6944.188 seconds. Peak measured process working set: 112037888 bytes. Primary cumulative CLR allocation: 84177747488 bytes, including evidence serialization; this is not peak live memory.

All arms reserve the same 2112 bytes of neuron/glial/session persistent data, 65536 additional diagnostic bytes and unchanged 262144-byte legacy snapshot/fork admission ceiling. Combined admission categories reserve 327744 bytes, with program capacity 8×4096 reported separately because baseline categories overlap. Full primary code sizes are A: Recency 3535, Fitness 3559, Behavior 3828; B/C/D: 3758, 3782, 4051 bytes. Synthetic maximum-charge preflight tested four development seeds, with first activation at most 7632/8192 and retention at most 386/8192 instructions; this is fixture coverage, not exhaustive proof for every possible archive. The exact legacy admission calculation is PublicationStorageBudget + twice replacement code + twice communication storage + twice (neuron RAM + circuit code + count×266 + pending-event capacity×40 + link capacity×24 + candidate bytes) + live fabric×24 + neuron count×8. No admission ceiling was raised. Same capacity does not mean equal work.

## Independent hypothesis conclusions

H1: not established. B discovered 32 correct components and recorded 165 component-attempts of correct availability, versus 33 and 177 in A. The matched endpoint-aware control did not improve these aggregate descriptive outcomes. Lower loss counts (17 versus 18) occur alongside fewer discoveries and do not by themselves show better preservation.

H2: active regulation changes actual archive retention in 56/108 paired C/B cases and 56/108 C/D cases. C discovered 38 correct components versus 32 in B/D and recorded 226 correct component-attempts of availability versus 165. These are descriptive increases of 6 discoveries and 61 component-attempts, accompanied by 23 loss events versus 17. They support an observed change in useful-component trajectories, but do not isolate improved survival from changed discovery opportunities or establish a reliable preservation advantage.

H3: Not demonstrated: no complete installed solution in any configuration.

H4: Not demonstrated: no correct installed circuit from independently retained components.

H5: resource capacities were matched and actual costs measured. With no installed successes, there is no demonstrated functional efficiency benefit; lower cost of failure is not work-to-solution improvement.

## Required questions

Q1. No endpoint-preservation advantage was established: B had slightly fewer discoveries and correct-component availability than matched A (32/165 versus 33/177).

Q2. Active modulation: 56 C/B and 56 C/D archive trajectories differ. B/D archive and proposal differences are 0/0. This separates active influence from sham overhead.

Q3. Individually correct components are discovered in A: 27/108 cases; B: 25/108 cases; C: 28/108 cases; D: 25/108 cases. Discoveries were sparse and highly uneven: across A/B/C/D, half-adder endpoint counts were [3,6]/[2,7]/[2,7]/[2,7]; half-subtractor [1,23]/[0,23]/[0,28]/[0,23]; OR+XNOR [0,0]/[0,0]/[1,0]/[0,0]. Preservation could matter for individual discoveries, but the components were not discovered and retained together often enough for joint assembly.

Q4. Complementary components are simultaneously available in A: 0/108 cases; B: 0/108 cases; C: 0/108 cases; D: 0/108 cases. This is availability, not proof of successful selection or publication.

Q5. Correct endpoint recombinations: A: 0; B: 0; C: 0; D: 0; complete installed successes: 0. All failed recombinations are counted.

Q6. Active glial synthesis advantage: NOT_ESTABLISHED. A versus C alone is not an astrocyte-specific test.

Q7. Matched modeled resources and separate cost distributions support fair accounting. No functional gain remains to establish after accounting for work.

Q8. Aggregate conditional credit events total 878 across active/sham bookkeeping. Such credit is not individual correctness. The report-audit artifact separately counts correct endpoint observations without conditional credit, credit attached to incorrect components, and protected correct/incorrect identities. Sparse-credit mechanics and any missed useful components make reward sparsity a plausible limitation, but this experiment does not isolate reward informativeness from search and capacity.

Q9. A future richer-local-credit study would be justified by repeatable private evidence of useful local components receiving no eligible credit, or useful components lost despite discovery, plus a preregistered information-matched intervention. Use observable local activity, controlled one-endpoint interventions and aggregate outcome differences; do not expose expected labels, held-out outcomes or private per-output correctness. Compare against simpler equally resourced retention and retain separate functional, mechanistic and cost outcomes.

## Classifications

- ENGINEERING_VALIDITY: PASS_FOR_EXECUTED_PANEL
- ENDPOINT_PRESERVATION_ADVANTAGE: NOT_ESTABLISHED
- GLIAL_RETENTION_EFFECT: OBSERVED_ARCHIVE_RETENTION_EFFECT
- GLIAL_SYNTHESIS_ADVANTAGE: NOT_ESTABLISHED
- FUNCTIONAL_COMPONENT_REUSE: NOT_OBSERVED
- CROSS_TASK_SYNTHESIS_ROBUSTNESS: NOT_ESTABLISHED
- RESOURCE_FAIRNESS: MATCHED_MODELED_CAPACITY_WORK_REPORTED
- SEALED_TRANSFER: NOT_RUN
- META_LEARNING: NOT_TESTED
- AUTONOMOUS_TOPOLOGY_DISCOVERY: NOT_TESTED

The neutral scaffold control is redundant with the primary HALT-only initialization. Other prepared ablations were engineering-only, not extra confirmatory samples. No persistent cross-task memory, meta-learning or topology discovery was tested.

## Reproduction

Use the commands in preregistration with this binary-reproduction detail: .NET embeds the Git source revision in assembly metadata. The frozen binaries were built at dc36c7f74093d92ed2add755907e6184114b73cc, before the freeze commit. For byte-identical rebuilds, run dotnet build tools/Anam.Experiment007FC2 -c Release -p:SourceRevisionId=dc36c7f74093d92ed2add755907e6184114b73cc (same .NET SDK, source paths and frozen source files), then verify binary hashes. Rebuilding without this property after a later commit changes metadata and should correctly fail the hash guard. Build the solution, run historical/C2 preflight, verify frozen hashes, then execute the matrix in a new directory. Every case process writes a primary and fresh trace; a second process must reproduce both. Analysis reads completed outputs and creates new files; create its destination directory first. To reproduce this report, run scripts/report-experiment007fc2.cjs only where report artifacts do not already exist. Complete artifact and trace hashes are recorded in the manifest; use scripts/check-experiment007fc2-manifest.cjs to verify them. Historical and C1 evidence are neither regenerated in place nor overwritten.
