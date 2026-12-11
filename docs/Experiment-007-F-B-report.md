# Experiment 007-F-B Generator comparison

Status: **COMPLETED_FROZEN_V1**. 216/216 registered cases completed with independent-process exact replay. Original: 0/108 installed successes; Revised: 0/108 installed successes.

The full preregistered factorial was completed without changing generators, retention rules, seeds or budgets.

## Design

Original 007-E versus frozen 007FA-rotadd6-v1, three retention policies, three existing tasks and twelve fresh paired seeds. Every arm has the same 256-attempt cap and unchanged VM resources. Expected labels enter only the private evaluator. Seeds, source dependencies, binaries and analysis were SHA256-frozen before scientific execution. No 007-F-C component-preservation study, sealed panel, topology study or meta-learning claim. Installed-circuit necessity checks are inherited success validation only.

## Outcomes and cost

| Generator | Retention | Task | Installed success | Restricted mean attempts | Mean distinct candidates | Invalid attempts | VM instructions |
|---|---|---|---:|---:|---:|---:|---:|
| Original | Recency | half-adder | 0/12 | 256.00 | 176.42 | 123 | 8102215 |
| Original | Recency | half-subtractor | 0/12 | 256.00 | 176.42 | 123 | 8102195 |
| Original | Recency | OR+XNOR | 0/12 | 256.00 | 176.42 | 123 | 8102211 |
| Original | Fitness | half-adder | 0/12 | 256.00 | 141.00 | 111 | 7632892 |
| Original | Fitness | half-subtractor | 0/12 | 256.00 | 139.00 | 111 | 7641541 |
| Original | Fitness | OR+XNOR | 0/12 | 256.00 | 139.58 | 125 | 7646716 |
| Original | Behavior | half-adder | 0/12 | 256.00 | 156.08 | 115 | 7732605 |
| Original | Behavior | half-subtractor | 0/12 | 256.00 | 156.58 | 124 | 7797719 |
| Original | Behavior | OR+XNOR | 0/12 | 256.00 | 152.50 | 129 | 7796115 |
| Revised | Recency | half-adder | 0/12 | 256.00 | 184.75 | 167 | 11845375 |
| Revised | Recency | half-subtractor | 0/12 | 256.00 | 184.75 | 167 | 11845371 |
| Revised | Recency | OR+XNOR | 0/12 | 256.00 | 184.75 | 167 | 11845363 |
| Revised | Fitness | half-adder | 0/12 | 256.00 | 137.42 | 153 | 11346035 |
| Revised | Fitness | half-subtractor | 0/12 | 256.00 | 141.17 | 169 | 11350962 |
| Revised | Fitness | OR+XNOR | 0/12 | 256.00 | 139.67 | 155 | 11344700 |
| Revised | Behavior | half-adder | 0/12 | 256.00 | 161.50 | 157 | 11440951 |
| Revised | Behavior | half-subtractor | 0/12 | 256.00 | 153.67 | 177 | 11484160 |
| Revised | Behavior | OR+XNOR | 0/12 | 256.00 | 152.08 | 156 | 11442125 |

Unsuccessful complete-budget cases are right-censored at 256. Median attempts is undefined when fewer than half solve. Invalids, duplicates and no-ops consume budget. Candidate count efficiency is distinct from instruction cost; the revised generator performs more arithmetic per draw. Full per-case counts, raw-input held-out results, archive turnover and process resources are in results.json.

## Preregistered inference

Differences are revised minus original. Tests flip signs of twelve paired seed clusters, keeping all task/policy measurements within each cluster. Holm correction covers seven tests. Intervals are 20000-resample percentile seed-cluster bootstraps.

| Contrast | Success-rate effect | Bootstrap 95% | Exact p | Holm p |
|---|---:|---|---:|---:|
| Revised minus Original pooled | 0.000000 | 0.000000 .. 0.000000 | 1 | 1 |
| Revised minus Original Recency | 0.000000 | 0.000000 .. 0.000000 | 1 | 1 |
| Revised minus Original Fitness | 0.000000 | 0.000000 .. 0.000000 | 1 | 1 |
| Revised minus Original Behavior | 0.000000 | 0.000000 .. 0.000000 | 1 | 1 |
| Interaction Fitness minus Recency | 0.000000 | 0.000000 .. 0.000000 | 1 | 1 |
| Interaction Behavior minus Fitness | 0.000000 | 0.000000 .. 0.000000 | 1 | 1 |
| Interaction Behavior minus Recency | 0.000000 | 0.000000 .. 0.000000 | 1 | 1 |

Generator-success advantage: **NOT_DEMONSTRATED**. An observed solution is not by itself a statistically supported discovery advantage. Null findings and degenerate zero-success intervals are not equivalence evidence. Per-task McNemar tests are descriptive and unadjusted. Retention interactions must not be interpreted as meta-learning.

## Mechanisms and preservation

429453 emitted random draws independently verified against arithmetic formulas, with exact parent/donor genome construction for every completed attempt. Per-case mutation no-ops, unchanged recombination, self-donation, archive structure/behavior duplicates, publication origins and cross-generator overlap are in analysis.json. Historical 007-D/007-E/007-F-A manifest hashes and all frozen dependencies verified. Original files were never rewritten. Each case was replayed in a fresh process; deterministic metrics and compressed trace hashes match.

Scientific case traces were consolidated by streaming one case at a time. Independent replay traces and process logs remain under results/007fb-confirmatory-v1. Total primary CPU 613.672 s; replay CPU 613.344 s; peak working set 104046592 bytes. CPU-only; no model services or GPU.

## Limits and next step

This inference concerns a fixed panel of three tasks, twelve deterministic seed clusters, a two-entry archive and three tokens per endpoint. All Boolean rows occur during training; held-out raw values assess robustness, not unseen truth tables. Coverage improvements do not ensure joint functional discovery. Any follow-up, including 007-F-C, needs a separate preregistration and user authorization.

Artifacts: preregistration, seeds, freeze, results, analysis, this report, compressed traces, manifest. Branch experiment/007fb-generator-comparison. Reproduction uses the frozen tool project and scripts; writers refuse existing scientific output directories.
