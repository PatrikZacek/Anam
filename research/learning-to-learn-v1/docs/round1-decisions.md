# Development decision at the end of round 1

The comparison used 24 matched histories and 12 mismatched histories, with equal numbers in each physical-feature stratum. Each branch made 32 target predictions per history. The table gives mean target error percentages. These measurements determined the selection before generating the confirmation seeds.

| Rule | Matched | Mismatched | Decision |
|---|---:|---:|---|
| Last observation for each cue | 27.73 | 26.30 | Eliminate as fixed comparator |
| Per-cue evidence bounded at ±3 | 27.21 | 26.82 | Eliminate as fixed comparator |
| High cue bit only | 29.95 | 32.03 | Eliminate |
| Low cue bit only | 32.03 | 25.26 | Eliminate |
| Two-feature symmetric maximum likelihood | 18.75 | 15.89 | Select fixed comparator |
| Fixed high-bit bias +1 | 18.75 | 15.89 | Tied on matched loss, eliminated by tie-break |
| Fixed low-bit bias −1 | 18.75 | 16.15 | Tied on matched loss, eliminated by tie-break |
| Fixed high-bit bias +4 | 28.39 | 28.65 | Eliminate |
| Fixed low-bit bias −4 | 25.00 | 20.57 | Eliminate |
| Adaptive bound 1, retain / reset | 13.80 / 19.01 | 21.35 / 15.89 | Eliminate. Lower mismatch cost, weaker matched gain |
| Adaptive bound 4, retain / reset | 12.24 / 19.01 | 33.59 / 16.15 | Select for the registered matched-transfer claim |

The selected candidate exceeded both 10% development point thresholds. Search closed after this first round. The full configuration digest, source and binary bundle digest, stratum scores and raw outcomes are retained in evidence/round1-selection.json, evidence/development-build03 and runs/round1. The measured search cost was 15.52 worker-tree CPU seconds and 16.0 charged seconds including the watchdog and rounding. All eleven configurations used this same panel worker. Per-candidate simulated work is recorded in the history summaries. Since CPU was measured for the process, itemized CPU estimates for individual configurations would be artificial.

The initial build stopped on an inaccessible user NuGet configuration. A second attempt stopped when PowerShell split two MSBuild switches. The third attempt used offline restore with the switches quoted and compiled successfully. These attempts preceded learner execution and retain their individual output and resource sidecars. No scored development history was replaced. Source bundle SHA-256s identify the actual implementation for each development row. A bound of 12 was also exercised on fixed mechanical inputs as a saturation test. Even counted as a further configuration, twelve is below the campaign limit of 24.
