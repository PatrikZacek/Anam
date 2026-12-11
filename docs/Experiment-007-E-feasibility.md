# Experiment 007-E: engineering feasibility

The broader joint learner fits the unchanged architecture. RAM remains 256 bytes per neuron, eight neurons are allocated, and all code is below the 4096-byte cap. Engine, Core, ISA and historical protocol source are unchanged. The 132-byte frame and predicates R0=A, R1=B, R2=0, R3=1 are preserved.

007-D was reproduced twice in separate processes: candidate 157, accepted scores 1/2/3/4, training 4/4, held-out 16/16. Both compressed traces match its original artifact exactly. The complete historical regression executable passed before implementation. Existing dirty changes were copied without reset, stash or discard; initial007e.json records preimages. Development occurred in a writable working copy; the requested repository branch was created without discarding dirty work.

The grammar is exactly 006D's 149 cells: NOP 1, MOV/ADD/SUB 16 each, GT 64, CONST 16, JZ 16 and JMP 4. Each endpoint has three independently editable four-byte cells. There are 3,307,949 programs per endpoint and 10,942,526,586,601 pairs (the exact product is supplied in the freeze). Branches may loop and consume the trial budget; these candidates are rejected and charged. No target-specific opcode subset is used. Private full-state analysis and actual VM validation established all sixteen Boolean functions; exported evidence contains counts, flags and witness hashes only.

| RAM bytes | Purpose |
|---|---|
| 0–131 | Reused complete candidate frame |
| 132–137 | Initialization, systematic carry cursor, done, 16-bit attempt count, installed best score |
| 138–143 | Six current canonical tokens |
| 144–151 | Exposed score, validity, endpoint genome pointer, cell index/write pointer and operand scratch |
| 152–159 | Operator, parent slot, donor slot, cell, occupancy, mutation pointer, eviction slot, FIFO cursor |
| 160–170 | Eleven indexed random draws, then reused transaction descriptors |
| 171–187 | Archive entry zero: six tokens, eight actual outputs, score, two-byte identity |
| 188–199 and 244–248 | Identically sized archive entry one |
| 200–243 | Unchanged joint behavior response v2 |
| 249–255 | Seven unused bytes |

An entry is eligible only after valid complete ready observations; readiness is therefore implicit. The current genome uses six bytes; retained genomes use twelve. Each archive identity addresses audit-only provenance. Parent and donor slots refer to the pre-generation archive, whose identities are captured before replacement. No host archive participates in selection. Trial costs are audit-only because v2 does not expose the old v1 cost field. Random state is bounded transient registers plus the 16-bit episode counter; no growing state exists.

Code sizes: A 2149, B 3523, C 3537, D 3806 bytes. Supported operations are independent restart, arbitrary canonical-cell substitution, swap with the first cell of the selected endpoint, and same-position one-cell recombination. Operand-only mutation and whole-endpoint replacement are not separate operators. Two retained full joint genomes fit without architecture changes.

Engineering validation uses seed 12345 and constant-label pairs, never the confirmatory pairings. Changing evaluator training labels from (0,0) to (15,15), with publication disabled in both branches, changes C's candidate 11 and D's candidate 7. A and B remain identical through 256 candidates. Reward-disabled runs with different private labels have identical learner RAM. Full parent/donor tokens, canonical decoding against an independent oracle, construction writes, staging, trial isolation and snapshot continuation pass. Full 256-case engineering traces replay exactly. Observed peak working set was about 122 MiB; the scientific ceiling remains 512 MiB. This is sampled process memory, not an OS-enforced allocation quota.

Controls separately disable editing, publication, aggregate reward, behavior, memory and recombination, plus leave the initial scaffold inactive. No-recombination uses substitution in the same opportunity slot; no-behavior reduces D to fitness retention with absent signatures. Constant-target controls validate mechanics and do not measure confirmatory search advantage.

No representation or resource block has been established. Engineering results demonstrate a feedback-dependent mechanism, not superior search. Scientific execution requires the separate preregistration and frozen source hashes.
