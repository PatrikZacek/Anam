# Prospective opt-in diagnostic profile 008C1B-D200K

Recorded after the original-profile engineering run and before any D200K validation. Not a C2 freeze. The original profile blocked all 20 development cases, at 257–272 completed probes, despite 40 completed main opportunities. Its results and traces remain at `results/experiment-008-c1b/original-profile`. No crossed-association success values were used to select changes.

The original 100,000 allowance covered cumulative VM audit and extra evidence records across a case. D200K sets only that aggregate allowance to **200,000**. Each individual VM keeps its original **100,000** audit buffer, all instructions and provenance enabled, and conservative activation reservations. No Engine/SimulationOptions/neuron factory change. The ledger still stops at **8,192 deliveries** or **2,000,000 VM instructions** across all live/clone operations, and every inherited VM bound remains active. Main training remains 40 opportunities. All S0/SC/SSC/DATA/SHUFFLED cases use exactly the same profile.

Streamed operation costs from the preserved original-profile trace, including one evidence record per operation:

| Operation | Required count | Maximum observed audit cost per operation | Conservative contribution |
|---|---:|---:|---:|
| Main and detached training episodes | 72 | 562 | 40,464 |
| All probes | 288 | 411 | 118,368 |
| Fresh initialization roots | 3 | 16 | 48 |
| Retention | 1 | 273 | 273 |
| Case-end evidence | 1 | 1 | 1 |
| Sum | | | **159,154** |

200,000 supplies **40,846 records (25.66%)** above this conservative extrapolation, which applies the most expensive observed operation to every operation of its class. This is an empirical engineering estimate with reserve, not a formal upper bound for arbitrary future bytecode. The complete validation must still enforce the actual totals; no success is assumed. The independent cost-envelope artifact and original trace remain available.

The diagnostic shortening has already passed 128 short/full window equivalence pairs and seven classifier boundaries. No additional sampling reduction is made merely to fit under 100,000. Trajectories remain at 2/4/6/8 with all specified endpoints, interventions and robustness grids.

Memory rationale: the aggregate ledger holds five fixed category vectors, not aggregate audit arrays. Each machine retains its bounded audit; each complete operation is streamed to gzip and then released. Larger aggregate evidence does not require a larger VM audit buffer. Original-profile runtime sampled peak was 179,425,280 B and conservative watchdog-lifetime sum 185,679,872 B. This is feasibility evidence, not proof of D200K memory compliance: D200K must be measured against the unchanged **512 MiB process-sum** ceiling. Compilation has a separate 2 GiB guard.

Validation will use one history (five whole cases) per worker invocation, and independently replay each history. No case is divided across processes, and there is no ledger restart within a case. The same PowerShell process is both sequential orchestrator and watchdog; only one worker runs at a time. The existing 180-second invocation deadline is unchanged. Splitting histories keeps a slower independent replay from approaching that deadline; it does not alter exposure, accounting or scientific units.

A reporting-only change charges the case-end record before serializing its totals, rather than afterward; original-profile source preimages are preserved. No observed response or VM work changes. The CLI gains selection of engineering history 0..3 and rejects other profiles/history IDs. All of this remains engineering evidence only.
