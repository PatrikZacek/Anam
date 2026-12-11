# Experiment 007-G — engineering feasibility

The 007-G branch was created from actual HEAD 8ee8046 with the complete dirty C2 working tree retained. A baseline inventory hashes all 396 original tracked/untracked files. The original C2 manifest check passed before any implementation. Subsequent verification covers 5,064 entries across E/FA/FB/C1/C2; three extended engine files resolve to byte-identical preimages in `Experiment-007-G-preserved`. No original result, freeze, seed, manifest, report or compressed scientific trace was changed. Those preimages are needed when reproducing historical source builds; current opt-in engine extensions are not falsely represented as historical source bytes.

The historical C2 evidence reports 0/432 complete installations, 56/108 changed C/B trajectories and no complementary correct archive pair. Its conditional-credit counts motivate a controlled information intervention but do not prove a single cause, nor classify partial improvements as false reward. The 007-G work leaves those conclusions intact.

The algebraic oracle exhausts all 8,192 required equalities. Independent real-VM checks exercise both endpoints, constants 0/1/2, a sensory copy, and nontermination against neutral binary target combinations. For each valid pair, VM-derived P credit equals the separate direct O contract and an independent private computation. Constant 2 is compared exactly, without clipping. Invalid/missing observations are not legitimate zero. K0/K1 are built through the existing canonical decoder from tokens [121,0,0] and [122,0,0], with executed writes into the neutral correlated frame. They are measuring scaffolds, not discovered programs.

Tests exercise immutable candidate identity, changed training revision, wrong/scrambled endpoint, repeated K0, cancellation, altered base RAM, invalid binary-target contract, detached buffer aliasing, corrupted framing, missing response, candidate nontermination/fault and budget rejection, disabled editing/feedback/commit, sum above four, stale final publication, a forbidden inter-endpoint edge, incomplete scheduling, exact VM construction reconstruction, legal zero retention, strict ties, measured perfect preservation, final joint transport, atomic publication and detached 16/16 on a neutral constant fixture. Checkpoint replay is supported after the first probe has been aborted; arbitrary open-transaction checkpoints remain rejected by the existing engine.

The policy is deliberately separate from C1 Behavior. Final compiled sizes: J 3487 B, P 3631 B, O 3524 B. Eight neurons, RAM, ISA and original trial/activation limits are unchanged. The eager original generator is moved into its own charged activation; no RNG draw is consumed by probing. Twelve full-budget resource fixtures (J/P/O × development seeds 0,1,12345,65535) use feedback disabled, not confirmatory tasks. Additional reflected real-interpreter fixtures charge the full 4096 trial instructions on every query. No cap was raised to accommodate a failed scientific result.

The engineering results and independent trace hashes are sealed in the freeze JSON. The learner receives no expected labels in J/P. O is explicitly opted in through `DirectLocalScoreVersion=1`, records its VM-requested endpoint in every trial, and a local O trial is not commit-eligible. The same source implementation with contract version zero preserves legacy semantics and omitted JSON fields. All 19 isolated historical regression entry points passed, including C2 engineering; full historical scientific matrices and the full FA coverage census were not rerun. Hash verification is not described as a new matrix replay. The documented 006F CLR controls remain 0x18000000 heap limit and GCConserveMemory=9.

Engineering gates are sealed only after exact independent replay and bounded runner/auditor checks succeed: PAIR_PROBE_CREDIT_EXACT, VM_NATIVE_PROBE_CONSTRUCTION, LABEL_ISOLATION_PASS, REPLAY_PASS, RESOURCE_FEASIBILITY_PASS and HISTORICAL_PRESERVATION_PASS. Passing them authorizes the preregistered 108 cases, not a claim that synthesis or an advantage will succeed.

## Reproduction commands

From the repository root, with .NET 10 and Node.js, using new output paths:

```powershell
dotnet build tests/Anam.ActiveCredit.Tests
dotnet build tools/Anam.Experiment007G
dotnet tests/Anam.ActiveCredit.Tests/bin/Debug/net10.0/Anam.ActiveCredit.Tests.dll results/007g-engineering-new
dotnet tests/Anam.ActiveCredit.Tests/bin/Debug/net10.0/Anam.ActiveCredit.Tests.dll results/007g-engineering-replay-new
node scripts/verify-experiment007g.cjs results/007g-regression-new
node scripts/run-experiment007g.cjs results/007g-confirmatory-new
node scripts/analyze-experiment007g.cjs results/007g-confirmatory-new results/007g-analysis-new
node scripts/restore-experiment007g.cjs results/007g-detached-source-new
node results/007g-detached-source-new/scripts/run-experiment007g.cjs results/007g-detached-confirmatory-new --detached
```

The scientific runner verifies the frozen sources/binaries, executes one case per process under an external 180 s timeout, independently replays it, and audits it before continuing. It refuses existing output directories. The source bundle includes the actual dependency closure, including necessary pre-existing uncommitted historical sources; the freeze commit is not falsely claimed to contain those changes in its ordinary source tree. No reset, stash, discard or broad Git staging was used.

The bundle also contains the exact frozen runtime binaries. Detached reproduction does not reverify or claim to replay the old historical matrices. The one-time freeze command is `node scripts/freeze-experiment007g.cjs`; it requires the sealed primary/replay engineering evidence and refuses an existing freeze. The explicit per-case command is `dotnet results/007g-frozen/bin/Anam.Experiment007G.dll <J|P|O> <seed> <first-mask> <second-mask> <new-directory> ANAM-007G-v1`.
