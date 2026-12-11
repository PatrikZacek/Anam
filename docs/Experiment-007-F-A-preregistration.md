# Experiment 007-F-A preregistration (engineering only)

Recorded before implementation or evaluation of revised designs, 2026-11-06.
Frozen source and evidence remain byte-identical. No scientific target evaluation or new target labels.

Census: enumerate 0..65535 at seed 0; distinguish uniform internal old counter words from actual old episode mapping (nonzero high-byte predicate). Also check seeds 1,12345,65535 for conditional support. Select designs only on these engineering metrics, recording rejected designs.
Gate: all six restart marginals and all six substitution contexts (operator=1, position=p) cover all 149 tokens; at least 32768 distinct restart genomes (over 21 times the 1536 internal-word baseline); exact arithmetic oracle/VM equality; replay; 256-byte RAM, 4096-byte complete policy and unchanged activation instruction cap. Report distributions, pairwise contingency tables and mutual information, operator/position and parent/donor tables, collisions and no-ops. Domains alone imply no independence. At most 16 bits of entropy per fixed-seed census is unavoidable.

Matched demonstrations: seeds 0,1,12345,65535; 256 attempts each; neutral empty, identical and distinct archives; old and revised generators. Retention checks use fabricated ready signatures and neutral aggregate scores, never task labels. Record VM-generated genomes, draws, identities, provenance, validity and instruction counts. Analytical candidates are explicitly separate.

Preservation: verify historical manifests before and after; full historical regression and exact 007-E replay to new output paths. Never rewrite historical evidence. CPU only; record wall time, process CPU, peak working set and logical instruction counts. No 007-F-B or component-preservation study. If any requirement remains unverified, decision is PARTIAL or BLOCKED, never PASS.
