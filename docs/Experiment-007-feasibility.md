# Experiment 007: representation feasibility

Status: **representation verified; synthesis implementation incomplete**. This is an engineering report, not a confirmatory study.

Representation gate: **REPRESENTABLE_UNCHANGED** for the complete half-adder under serialized inputs. A private, host-assembled circuit executed all four training and sixteen held-out pairs in the real VM. Both outputs were independently ready, correctly correlated and correct. No ISA, Engine, Core, RAM, code, event or instruction limit was changed. This does not qualify as JOINT_SYNTHESIS.

## Evidence and scope

`tests/Anam.Tests/Experiment007FeasibilityTests.cs` contains private witnesses, not a learner. The witness programs are never supplied to a search policy. Each uses the existing three-cell grammar and unchanged 132-byte frame. Source predicates reside at neurons 0 and 2; independently computing endpoints are neurons 1 and 4. Four host-authored sensor-to-endpoint links broadcast the predicate values. Eight neurons and 256 bytes RAM per neuron remain allocated. The mathematical reference exists only in this test evaluator.

The baseline is explicitly the **host-assembled independent component baseline** requested by the protocol. It prescribes two independent components; no structural discovery or computational cooperation is claimed. Output identity is the neuron ID. RAM[0] holds value, RAM[1] readiness and RAM[2..3] correlation. Completion additionally requires a drained scheduler and no VM fault. Valid zero is distinguished from absent output.

| Feasibility question | Evidence |
| --- | --- |
| Two independently observable outputs | Yes, two endpoint RAM records read after VM execution. |
| Output identity | Existing neuron IDs 1 and 4; swapping their computations reduces joint correctness. |
| Same input correlation | Yes for serialized epochs; both bytes checked. Interleaved epochs are not reliably retained. |
| Each required function in current grammar | Yes, private witness uses existing fixed-width cells and actual VM. |
| Complete half-adder within eight neurons | Yes, four programmed participants, four unused. |
| ISA changes | None needed for representation. No ISA redesign has been shown necessary for synthesis. |
| Atomic updates of all computational programs | Not supported by the current circuit proposal: one ProgramTarget and one Code buffer. |
| Isolated complete joint evaluation | Existing forks isolate member state, but training, scoring, replay evaluations and VM-visible observations designate one output. Joint scoring is not implemented. |
| RAM and instruction sufficiency | Execution fits unchanged limits. Two unchanged frames need 264 bytes, exceeding one 255-byte STAGE buffer. This is a layout limitation, not proof that compact staging is impossible. Joint learner/archives remain unaudited. |

## Tested limitations

The v2 inbox has one correlation and one per-source seen bitmap per receiver. A newer epoch supersedes an incomplete older epoch. The receiver frame also has only one correlation and one pair of source slots. The test interleaves correlations 1 and 2: correlation 1 never becomes ready; correlation 2 completes. Fixing only the evaluator cannot recover discarded input. This is the documented v2 contract, not a reason to silently change legacy behavior.

The current CBEGIN descriptor contains one replacement target. Its snapshot can include multiple neurons, and its edge list can atomically change multiple links, but CCOMMIT installs one program. A test includes four members and confirms that the second endpoint remains neutral. CTRIAL can mark an execution valid despite absent output, giving it zero correctness; CCOMMIT requires trial validity rather than a joint readiness gate. This is intentional legacy separation of execution validity and fitness, not an existing-experiment defect.

RECRUIT exists as an instruction and permitted link edits exist in circuit descriptors. However, recruitment is not a publication delta in CircuitProposal. Recruitment or other mutations inside a fork are not automatically published by CCOMMIT. Thus existing local structural plasticity is not sufficient evidence for Configuration D's complete atomic publication contract.

## Controls and tests

The new suite checks baseline training and held-out correctness, full fresh-VM replay, neutralization of either computational endpoint, removal of either endpoint's sensor-0 route, swapped endpoint identity, reversed input arrival, duplicate sensor transmissions, delayed input, expired transmissions, repeated epochs, and a concrete overlapping-correlation failure. Neutralized endpoints and blocked routes remain missing rather than valid zero.

The reverse-order and duplicate tests concern **input/sensor events**, not a new multi-output event collector. No such collector was implemented. Full mandatory 007 output-event transport and joint transaction fault-injection suites therefore remain pending. Legacy transaction regression coverage does not substitute for those new tests.

All 001–006F regression tests passed, followed by the new feasibility suite. The solution built without warnings or errors. The standalone engineering evidence is replayed in a second process and its gzip bytes compared. This is fresh-instance/process replay on the same computer, not cross-hardware or independent-runtime replication.

## Required next engineering work

Configuration S is **BLOCKED_ON_UNIMPLEMENTED_VERSIONED_CONTRACTS**, not scientifically tested. A narrow opt-in contract must encode multiple replacement programs, evaluate a complete pair, expose actual paired behavior without expected labels, enforce readiness/correlation/completion, and publish all validated deltas atomically. Its representation must fit byte-addressed RAM, perhaps by compact/shared framing or bounded staged slots; neither approach has been validated here. Concurrent epoch handling needs a separately versioned bounded transport/state contract. Preserve all legacy defaults.

Configuration D is **BLOCKED_ON_UNIMPLEMENTED_ATOMIC_STRUCTURAL_CONTRACT**. Existing link edits make a limited adaptive topology plausible, but recruitment and intermediate computation authorship require additional design and testing. D has not been proved impossible.

No major VM redesign has been established as necessary. Consequently this report is **not** an architectural impossibility finding or a completed execution of the requested Experiment 007. Implementation stopped at a measured engineering checkpoint. Do not interpret unimplemented contracts as proof that the user-authorized extensions cannot be built.

No policies, confirmatory seeds or learner configuration have been frozen. No scientific search, policy optimization or sealed transfer was run. No RAM expansion, Rust rewrite, model call, GPU workload or host-generated learner candidate was used.

## Reproduce

```powershell
dotnet build Anam.sln -m:1 --no-restore
dotnet run --project tests/Anam.Tests --no-build
dotnet run --project tests/Anam.Tests --no-build -- 007-feasibility results/007-fresh.json.gz
node scripts/verify-experiment007.cjs results/007-fresh.json.gz
```

Create `results` first if absent. The verifier compares compressed evidence with the checked-in trace and verifies manifest hashes. Timing and memory sidecars are excluded from deterministic equality.
