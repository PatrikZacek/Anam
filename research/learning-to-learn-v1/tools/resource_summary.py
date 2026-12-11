"""Verify conserved CPU charges and report hashes, then summarize by phase."""
import argparse
from collections import defaultdict
import hashlib
import json
from pathlib import Path

from meter import CAP_NS, DEFAULT_LEDGER, SEPARATE


def summarize(directory, relocations=()):
    rows = [json.loads(line) for line in (directory / "events.jsonl").read_text(encoding="utf-8").splitlines()]
    totals = defaultdict(lambda: {"runs": 0, "measuredCpuNs": 0, "chargedCpuNs": 0, "wallSeconds": 0,
                                 "maxProcessSumBytes": 0, "statusCounts": {}})
    starts = {}
    completed = set()
    experimental = 0
    for row in rows:
        key = row["id"]
        if row["event"] == "start":
            if key in starts:
                raise ValueError("Duplicate start")
            starts[key] = row
            continue
        if row["event"] != "end" or key in completed:
            raise ValueError("Invalid end event")
        source = starts[key]
        path = Path(source["report"])
        for old_root, new_root in relocations:
            if path.is_relative_to(old_root):
                path = new_root / path.relative_to(old_root)
                break
        raw = path.read_bytes()
        if hashlib.sha256(raw).hexdigest() != row["reportSha256"]:
            raise ValueError(f"Report hash mismatch: {path}")
        report = json.loads(raw)
        phase = row["phase"]
        if ((report["phase"], report["id"], report["status"], report["chargedCpuNs"]) !=
                (phase, key, row["status"], row["chargedCpuNs"]) or source["phase"] != phase):
            raise ValueError(f"Report provenance mismatch: {path}")
        if report["experimentCpuBeforeNs"] != experimental:
            raise ValueError(f"CPU carry mismatch: {path}")
        if phase not in SEPARATE:
            experimental += report["chargedCpuNs"]
        if report["experimentCpuAfterNs"] != experimental:
            raise ValueError(f"Incorrect CPU total: {path}")
        total = totals[phase]
        total["runs"] += 1
        total["measuredCpuNs"] += report["watchdogCpuNs"] + report["jobCpuNs"]
        total["chargedCpuNs"] += report["chargedCpuNs"]
        total["wallSeconds"] += report["wallSeconds"]
        total["maxProcessSumBytes"] = max(total["maxProcessSumBytes"], report["conservativeSumPeakBytes"])
        counts = total["statusCounts"]
        counts[row["status"]] = counts.get(row["status"], 0) + 1
        completed.add(key)
    pending = [start for key, start in starts.items() if key not in completed]
    reserved = sum(row["reservedCpuNs"] for row in pending)
    return {"phases": dict(totals), "closedInvocations": len(completed), "unreconciledInvocations": pending,
            "experimentalChargedCpuNs": experimental + reserved, "experimentalLimitNs": CAP_NS,
            "remainingExperimentalCpuNs": max(0, CAP_NS - experimental - reserved)}


if __name__ == "__main__":
    cli = argparse.ArgumentParser(description=__doc__)
    cli.add_argument("--ledger-dir", type=Path, default=DEFAULT_LEDGER)
    cli.add_argument("--relocate", nargs=2, type=Path, action="append", default=[],
                     metavar=("ORIGINAL_ROOT", "RESTORED_ROOT"), help="Resolve original report paths in a verified copy")
    args = cli.parse_args()
    print(json.dumps(summarize(args.ledger_dir, args.relocate), indent=2))
