# Experiment 007-F-C2 preregistration — version 1

Prospective controlled study. This document and the freeze must be committed before any confirmatory case. No C1 engineering case is a scientific observation. The C2 proposal, C1 evidence and historical 007-E/FA/FB sources and evidence remain untouched. User authorization is the explicit C2 protocol supplied for this branch.

## Questions and hypotheses

H1: endpoint-aware admission preserves individually correct components better than matched whole-pair retention (B−A). H2: active advice improves retention or reuse beyond B and sham D (C−B, C−D). H3: retention increases correct installed joint synthesis. H4: retained components from distinct previously observed records can cause a correct VM-authored recombinant installation. H5: benefits survive accounting for instructions, glial updates, modeled memory, duplicate proposals and CPU work. Report each independently. H1/H2 need not imply H3; retention influence alone is not learning benefit.

## Factorial and fixed substrate

432 cases: A/B/C/D × Recency/Fitness/Behavior × half-adder (masks 6,8), half-subtractor (6,2), OR+XNOR (14,9) × twelve paired fresh seeds. Row index is 2*(first input >127)+(second input >127); each mask bit is its private expected Boolean output. Training raw pairs are {0,128}²; held-out pairs are {1,127,129,255}². Held-out results test raw encoding robustness, not unseen Boolean rows.

Every arm allocates eight neurons with 256-byte RAM, sensors 0/2, initially HALT-only endpoints 1/4, VM learner 3 and four fixed input edges. Same 149-cell grammar, three editable cells per endpoint, 007FA-rotadd6-v1 generator, existing versioned observation/trial contracts and atomic two-program transactions. No target-dependent opcode set, initial component, witness, host ranking, host candidate generation, recruitment or topology discovery.

A uses the C2 two-phase compiler and whole-endpoint operator with the endpoint admission filter omitted; ordinary whole-pair Recency/Fitness/Behavior rules remain. B enables the C1 endpoint filter and no effective advice. C enables the identical filter and active C1 rules. D updates the same cells but transmits zero advice. B/D must have identical full learner RAM and decisions under paired inputs. A also transmits zero advice. Historical F-B is context only, not a primary matched control.

All arms have restart, single-cell substitution, within-endpoint reorder and whole-endpoint donation. Empty archives restart; one entry forces parent/donor zero. Invalid, duplicate, self-donor and unchanged attempts consume budget. A complete attempt consists of construction/trial and, for valid trials, retention/publication. Maximum 256 attempts; stop early only on installed 4/4 training score. Preserve held-out failures rather than retrying. Each activation remains capped at 8192 instructions; trial cap is 4096; additional complete-attempt guard is 16384 charged instructions. No code cap increase: 4096 bytes. All three primary policy code sizes and phases were checked before freeze.

## Retention and local credit

Each archive consists of two 17-byte joint records in the unchanged C1 RAM layout. B/C/D skip an admission when each current endpoint token triple is already represented at its corresponding endpoint across the two entries, unless current-identity advice overrides it. Otherwise ordinary policy logic selects admission/victim. Recency cycles victims; Fitness requires a strict score improvement over the lower-score victim; Behavior also admits equal-score behavior distinct from both records. Ties use the existing deterministic first-record convention. Protected victim redirects eviction to the other entry; if both are protected admission is refused.

C2 primary cells exactly reproduce C1: 16 mutable bytes per domain plus eight reserved configuration bytes. Activity/novelty alone cannot set stability. Only ready, active local execution with exactly that endpoint changed and positive aggregate joint-score difference from its archived parent earns conditional credit. New eligible identity receives six extra eligibility points, stability eight and lease eight. Eligibility is bounded by 15; protection requires eligibility ≥3, stability>0, lease>0. Eligibility/stability/lease decay by one per candidate; repeated identity cannot renew lease. Identity binding prevents advice moving to reused archive slots. Local observations contain no labels, individual correctness or held-out information. Both-endpoint changes cannot receive exclusive local credit. These rules are fixed without target-solving tuning.

## Resources and boundaries

All arms reserve 2048 neuron RAM bytes, 32 mutable glial bytes, 16 glial configuration bytes and 16 session bytes: 2112 persistent data bytes in those categories. Separate glial diagnostics reserve 65536 bytes. Existing program, synapse, communication, event, staging and trial/audit capacities remain the same in all arms. The unchanged snapshot/fork admission ceiling is 262144 bytes; additional glial/session/diagnostic reservation is 65600 bytes. The combined accounting ceiling for these admission categories is 327744 bytes; overlapping baseline categories must not be counted twice. This is modeled accounting, not CLR heap or working set. Report the legacy ledger formula and program capacity separately.

Per-case wall limit 45 seconds, sampled process working-set cap 512 MiB; independent process limit 180 seconds. At most four case processes run concurrently. Release diagnostic objects between cases and fresh-instance replays. Stream consolidated evidence. CLR allocation, process CPU/working set, trial instructions, all charged VM instructions and host regulatory updates are separate measures. Trial instructions are included in VM instructions. Do not add host updates to instructions as if costs were equal. Whole-study replay cost is separate from primary-case cost.

## Seeds and randomness

SHA-256 of ASCII `ANAM-007FC2-v1/confirmatory/<index>` with zero-based unpadded invariant decimal index, no BOM/newline. Interpret digest bytes 0 and 1 as unsigned little-endian UInt16. Scan indices upward until twelve seeds are accepted; reject duplicates and the frozen exclusion set. The seed artifact records every digest, index, exclusion source and rejection. Exclusions collect historical JSON fields named Seed or Seeds/PublicSeeds/SealedSeeds and explicit development seeds 0,1,12345,65535. The accepted seeds never run target-solving before freeze.

The fixed rotadd formula is L=(low(counter)+low(seed)+37*domain)&255, R=(high(counter)+high(seed)+73*domain)&255, K=(low(seed)+29*domain)&255. Six rounds: z=(17*R+K)&255; F=((z<<4)|(z>>4))&255; (L,R)=(R,(L+F)&255); K=(K+29)&255. Draw R%149. Domains 0..5 restart tokens; 6 operator modulo4; 7 parent modulo2; 8 position modulo6; 9 replacement; 10 donor modulo2. Demand execution follows frozen FA rules. This source has modulo bias and inter-domain dependence; paired seeds do not imply equal later trajectories.

## Outcomes and replay

Primary success requires VM-authored bytes, valid atomic publication, installed training score 4/4, independent held-out 16/16 with both outputs ready/correlated, frozen Core, exact provenance, fresh-VM and independent-process exact complete trace replay. A repeated execution is never an additional sample. Each case process runs twice from fresh instances; a second independent process repeats both. All four trace hashes must match. Resource, provenance or replay failure stops new scheduling; in-flight bounded cases finish and remain recorded. Do not repair and continue the same frozen version.

Private postrun endpoint classification requires a valid candidate and individually correct, ready, completed local outputs across all four rows. It cannot influence the learner. Record first distinct correct endpoint discovery, correct component availability after every attempt, loss from archive, simultaneous complementary availability, all recombinations including no-ops and failures, correct recombinations and installed donor provenance. Availability is based on exact endpoint token triples, not archive occupancy alone. Report counts and trajectories, noting that retention duration depends on discovery opportunities. Record duplicates, distinct structures/behaviors, eviction, behavior-identical archive episodes, protection/expiration, conditional credit and publication. Successful distinct-donor recombinants require donor removal/restoration ablations before a causal reuse conclusion; neutralizing final endpoints alone is insufficient.

## Statistical analysis

Twelve seed clusters keep all tasks, policies and configurations together. Primary family: B−A, C−B, C−D, D−B differences in solved fractions, averaged equally across nine task/policy cells per seed. Two-sided exact 4096 sign flips of paired cluster differences; Holm step-down familywise correction across four tests. Percentile bootstrap uses 20000 samples of twelve seed clusters with replacement, xorshift32 initialized to 2043 for each contrast, unsigned output divided by 2^32, indices floor(12*u). Sorted bootstrap indices 499 and 19499 give the 95% interval. Sign-flip threshold uses 1e-12 tolerance. Statistical edge tests cover all-zero and unanimous differences.

Report per-task/policy descriptive rates, per-case censor flags, restricted mean evaluations at 256, instruction/update/CPU/allocation distributions and all secondary mechanistic trajectories. No completed-panel inference if the matrix stops. Zero-success bootstrap intervals do not show equivalence. No significance from repeated traces. Secondary preservation comparisons are descriptive, not additional uncorrected confirmatory tests. Distinguish observed preservation differences from established general superiority. H5 requires actual functional benefit as well as cost accounting; lower cost of failed search is not work-to-solution improvement.

## Separate controls and scope

Prepared controls: zero eligibility; stability forced zero; disabled eligibility/stability decay AND hard expiry (bounded state, potentially persistent protection); scrambled local association swaps the changed-endpoint bitmap while preserving each domain's actual local observation, testing misassigned intervention credit (not an inert swap of OR-combined packets); disabled whole-endpoint recombination substitutes at the same opportunity; no aggregate reward; disabled code modification; neutral scaffold (identical to the already HALT-only primary scaffold, explicitly redundant). C2 versions preserve original C1 sources. These controls were checked with target-independent fixtures and are not in the 432 cases. No additional target-solving ablation panel is scheduled by this version; success-specific donor ablations are conditional postrun diagnostics and cannot tune primary rules.

SEALED_TRANSFER=NOT_RUN. No transfer gate is registered. No archive crosses tasks. META_LEARNING=NOT_TESTED; AUTONOMOUS_TOPOLOGY_DISCOVERY=NOT_TESTED. CPU-only, no model APIs or inference services.

## Execution and reproduction

From repository root:

```powershell
dotnet build Anam.sln --no-restore -m:1
dotnet build tools/Anam.Experiment007FC2 -c Release
dotnet build tests/Anam.HistoricalReplay
node scripts/verify-experiment007fc1.cjs results/NEW-c1-validation
dotnet tests/Anam.HistoricalReplay/bin/Debug/net10.0/Anam.HistoricalReplay.dll Experiment007FC2Tests
node scripts/verify-experiment007fc2.cjs --frozen
node scripts/run-experiment007fc2.cjs results/NEW-c2-matrix
# Independent case: use registered values from seeds/freeze:
dotnet tools/Anam.Experiment007FC2/bin/Release/net10.0/Anam.Experiment007FC2.dll C Behavior SEED 6 8 results/NEW-case
node scripts/analyze-experiment007fc2.cjs results/NEW-c2-matrix NEW-analysis-directory
```

The analysis refuses existing artifacts and never edits frozen outputs. The analysis verifies every primary/independent trace hash. C1 verification isolates the historical 006F regression with DOTNET_GCHeapHardLimit=0x18000000 and DOTNET_GCConserveMemory=9 without raising scientific memory caps. Freeze hashes include all relevant current sources, project files, execution/analysis scripts, binaries and historical artifact preservation. Commit only new C2 files; preserve unrelated staged/unstaged user work.
