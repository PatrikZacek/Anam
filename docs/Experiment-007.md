# ANAM — Experiment 007: autonomous compositional computation

**Engineering checkpoint only. The requested synthesis experiment is incomplete.** Representation passed; autonomous synthesis, policy comparison and sealed transfer were not run.

The private host-assembled baseline achieved joint correctness **4/4 training and 16/16 held-out**, with exact fresh-VM replay. It uses the unchanged VM, eight allocated neurons, two predicate sensors, two independent computational outputs and host-authored links. All 001–006F regressions and the new feasibility assertions passed. Existing evidence was hashed before changes and preserved.

Three implementation gaps prevent treating the existing learner as a 007 system: latest-only correlation handling loses overlapping inputs; circuit publication replaces only one program; training and behavioral observations contain only one output. A single staged copy of two unchanged 132-byte frames also exceeds 255 bytes. These are measured limitations of the existing contracts, not proof that a narrow versioned extension or compact representation is impossible. No major ISA redesign has been shown necessary.

| Claim | Result |
| --- | --- |
| MULTI_OUTPUT_REPRESENTATION | Demonstrated by host reference under serialized inputs. |
| JOINT_SYNTHESIS | NOT_RUN; no 007 learner implemented. |
| DISTRIBUTED_COMPUTATION | Two independent output neurons are necessary in the host baseline; no intermediate cooperation or learner discovery demonstrated. |
| AUTONOMOUS_TOPOLOGY_DISCOVERY | NOT_RUN. |

Neutralizing either output program or removing its sensor-0 route destroys complete readiness. Swapping output identities reduces correctness. These establish causal necessity in the baseline, not autonomous construction. No recruited neurons or learner-authored links exist to ablate. Whole-circuit novelty, semantic duplicates, recombination success and structural authorship measurements for learners are unavailable, not zero-valued scientific outcomes.

## Research questions

**Q1. Representation?** Yes, a complete private half-adder reference passes all twenty raw-input pairs using the current VM and grammar.

**Q2. Autonomous construction?** Unanswered. No complete multi-output learner or confirmatory run was executed.

**Q3. Is fragment reuse required?** Unanswered. Representation without reuse does not establish search necessity or sufficiency.

**Q4. Necessary distributed computation?** Each of two independent host-programmed outputs is necessary to this baseline. No cross-neuron computational intermediate is used; cooperative distributed synthesis is untested.

**Q5. Useful links without host topology?** Unanswered. All baseline links are host-authored; existing edit instructions alone do not demonstrate topology discovery.

**Q6. Policy effectiveness beyond isolated outputs?** Unanswered. No A/B/C/D runs, proportions or uncertainty estimates exist for 007.

**Q7. Reproduction and transfer?** Baseline execution reproduces exactly in fresh VMs and a separate process on this machine. Autonomous solution transfer and cross-machine replay are untested. The sealed gate is unmet.

**Q8. Architectural limitations?** One program per proposal, scalar evaluation/observations, single-epoch receiver state, byte-sized STAGE and RAM addresses, and no atomic recruitment delta constrain progression. A 264-byte pair of unchanged frames cannot occupy one 255-byte stage. Compact or multi-stage designs remain open; this is not a general memory impossibility proof.

No conclusion about general arithmetic, meta-learning, invented learning strategies, long-term memory, self-organization, intelligence or consciousness follows. The ISA stabilization milestone is **not met**, because reproducible joint synthesis has not been established. Do not start a Rust rewrite on this evidence.

Detailed limitations, tests and reproduction commands are in `Experiment-007-feasibility.md`. Machine-readable artifacts explicitly distinguish engineering evidence from absent scientific results. `Experiment-007-freeze.json` is marked NOT_FROZEN for scientific use.
