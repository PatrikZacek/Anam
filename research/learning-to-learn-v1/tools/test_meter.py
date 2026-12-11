"""Synthetic process, accounting, timeout and memory fixtures. No scientific cases."""
import argparse
import hashlib
import io
import json
import os
from pathlib import Path
import subprocess
import sys
import time

from meter import CAP_NS, prior_usage
from win_job import Job


HERE = Path(__file__).resolve().parent


def worker(mode):
    if mode == "orphan":
        # Exit with a live child. Its work must still be waited for and charged.
        subprocess.Popen([sys.executable, "-B", __file__, "--fixture", "child"])
    elif mode == "child":
        start = time.process_time()
        while time.process_time() - start < .125:
            pass
        time.sleep(.3)
        print("child completed", flush=True)
    elif mode == "timeout":
        subprocess.Popen([sys.executable, "-B", __file__, "--fixture", "wait"])
        time.sleep(8)
    elif mode == "wait":
        time.sleep(8)
    elif mode == "memory":
        data = bytearray(100 * 1024**2)
        for index in range(0, len(data), 4096):
            data[index] = 1
        time.sleep(2)
    elif mode == "failure":
        sys.exit(9)
    elif mode == "cpu":
        until = time.monotonic() + 8
        while time.monotonic() < until:
            pass


def validate(output):
    output.mkdir(parents=True, exist_ok=False)
    ledger = output / "fixture-ledger"
    summary = {}

    def measured(label, phase, mode, timeout, status, limit=None):
        report_path = output / (label + ".json")
        command = [sys.executable, "-B", str(HERE / "meter.py"), "--phase", phase,
                   "--ledger-dir", str(ledger), "--report", str(report_path), "--timeout", str(timeout)]
        if limit:
            command += ["--limit-mib", str(limit)]
        command += ["--", sys.executable, "-B", __file__, "--fixture", mode]
        result = subprocess.run(command, check=False, capture_output=True, text=True)
        assert report_path.is_file(), (command, result.stderr)
        report = json.loads(report_path.read_bytes())
        assert report["status"] == status, report
        assert result.returncode == int(status != "PASS")
        assert report["jobProcessesStillActive"] == 0 and report["jobCpuNs"] > 0
        assert report["chargedCpuNs"] >= report["jobCpuNs"] + report["watchdogCpuNs"]
        events = [json.loads(line) for line in (ledger / "events.jsonl").read_text().splitlines()]
        digest = hashlib.sha256(report_path.read_bytes()).hexdigest()
        assert events[-1]["reportSha256"] == digest and events[-1]["status"] == status
        summary[label] = {"status": status, "sha256": digest, "started": report["jobProcessesStarted"]}
        return report

    orphan = measured("descendant", "engineering", "orphan", 10, "PASS")
    assert orphan["jobProcessesStarted"] >= 2 and len(orphan["pidBirthSamples"]) >= 2
    assert "child completed" in (output / "descendant.json.stdout.txt").read_text()
    assert orphan["jobCpuNs"] >= 125_000_000
    timeout = measured("timeout", "engineering", "timeout", .8, "TIME_LIMIT_EXCEEDED")
    assert timeout["jobProcessesStarted"] >= 2 and timeout["workerExitCode"] != 0
    memory = measured("memory", "stress", "memory", 8, "RESOURCE_LIMIT_EXCEEDED", 100)
    assert memory["conservativeSumPeakBytes"] > 100 * 1024**2
    failure = measured("failure", "replay", "failure", 8, "WORKER_FAILED")
    assert failure["workerExitCode"] == 9
    for phase in ["build", "analysis", "export"]:
        record = measured(phase, phase, "failure", 8, "WORKER_FAILED")
        assert record["experimentCpuAfterNs"] == failure["experimentCpuAfterNs"]
        assert record["limitMiB"] == (2048 if phase == "build" else 512)
    with (ledger / "events.jsonl").open(encoding="utf-8") as stream:
        assert prior_usage(stream) == failure["experimentCpuAfterNs"]
    partial = {"event": "start", "id": "interrupted", "phase": "main", "reservedCpuNs": CAP_NS}
    assert prior_usage(io.StringIO(json.dumps(partial))) == CAP_NS

    # Near-exhaustion uses an explicitly separate synthetic history. It never
    # fabricates a charge in the real campaign ledger.
    low_budget = output / "synthetic-near-cap"
    low_budget.mkdir()
    synthetic_charge = {"event": "end", "id": "interrupted", "chargedCpuNs": CAP_NS - 3_000_000_000}
    (low_budget / "events.jsonl").write_text(json.dumps(partial) + "\n" + json.dumps(synthetic_charge) + "\n")
    budget_report = low_budget / "stop.json"
    invocation = [sys.executable, "-B", str(HERE / "meter.py"), "--phase", "engineering",
                  "--ledger-dir", str(low_budget), "--report", str(budget_report), "--timeout", "10",
                  "--", sys.executable, "-B", __file__, "--fixture", "cpu"]
    stop = subprocess.run(invocation, capture_output=True, check=False, text=True)
    stopped = json.loads(budget_report.read_bytes())
    assert stop.returncode == 1 and stopped["status"] == "CPU_LIMIT_STOP", stopped
    assert stopped["experimentCpuAfterNs"] <= CAP_NS and stopped["jobProcessesStillActive"] == 0
    summary["cpuGuard"] = {"status": stopped["status"], "sha256": hashlib.sha256(budget_report.read_bytes()).hexdigest(),
                           "remainingNs": CAP_NS - stopped["experimentCpuAfterNs"]}

    # A live nonmember PID cannot be adopted, even if injected into a snapshot.
    job = Job()
    try:
        assert job.sample_generation(os.getpid()) is None
        with open(os.devnull, "rb") as std_in, open(os.devnull, "wb") as std_out:
            with open(os.devnull, "wb") as std_err:
                job.launch([sys.executable, "-B", __file__, "--fixture", "wait"], std_in, std_out, std_err)
        first = job.sample_generation(job.pid)
        assert first[0] == job.birth
        job.birth += 1
        try:
            job.sample_generation(job.pid)
        except RuntimeError as exc:
            assert "generation changed" in str(exc)
        else:
            raise AssertionError("Mismatched PID birth accepted")
        job.kill()
    finally:
        job.dispose()

    data = {"status": "PASS", "fixtures": summary, "partialReservationPreserved": True,
            "unrelatedProcessExcluded": True, "wrongWorkerBirthRejected": True,
            "experimentalCpuNsInFixtureLedger": failure["experimentCpuAfterNs"],
            "note": "Nested fixtures use a separate synthetic ledger. The outer campaign watchdog charges their OS job tree once."}
    with (output / "checks.json").open("x", encoding="utf-8") as stream:
        json.dump(data, stream, indent=2)
    print(json.dumps(data))


if __name__ == "__main__":
    parser = argparse.ArgumentParser()
    args = parser.add_mutually_exclusive_group(required=True)
    args.add_argument("--output", type=Path)
    args.add_argument("--fixture", choices=["orphan", "child", "timeout", "wait", "memory", "failure", "cpu"])
    settings = parser.parse_args()
    if settings.fixture:
        worker(settings.fixture)
    else:
        validate(settings.output)
