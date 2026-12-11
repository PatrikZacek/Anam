"""Run one bounded process tree, preserving reports and CPU charges on failure."""
import argparse
import contextlib
import hashlib
import json
import math
import msvcrt
import os
from pathlib import Path
import sys
import time
import traceback
import uuid
import _winapi

from win_job import Job, snapshot


CAP_NS = 6 * 60 * 60 * 1_000_000_000
SEPARATE = {"build", "analysis", "export"}
PHASES = ["engineering", "pilot", "search", "stress", "main", "replay", *sorted(SEPARATE)]
DEFAULT_LEDGER = Path(__file__).resolve().parents[1] / "engineering" / "resource-ledger"
POLL_SECONDS = .025
GUARD_NS = 2_000_000_000


def flush(stream):
    stream.flush()
    os.fsync(stream.fileno())


def append(stream, record):
    stream.write(json.dumps(record, separators=(",", ":"), allow_nan=False) + "\n")
    flush(stream)


@contextlib.contextmanager
def exclusive_ledger(directory):
    directory.mkdir(parents=True, exist_ok=True)
    # Windows automatically releases the byte-range lock if the watchdog dies.
    with (directory / "mutex").open("a+b") as lock:
        lock.seek(0)
        msvcrt.locking(lock.fileno(), msvcrt.LK_NBLCK, 1)
        try:
            with (directory / "events.jsonl").open("a+", encoding="utf-8") as stream:
                stream.seek(0)
                yield stream
        finally:
            lock.seek(0)
            msvcrt.locking(lock.fileno(), msvcrt.LK_UNLCK, 1)


def prior_usage(events):
    starts = {}
    charges = {}
    for line in events:
        row = json.loads(line)
        key = row["id"]
        if row["event"] == "start" and key not in starts:
            starts[key] = row
        elif row["event"] == "end" and key in starts and key not in charges:
            charges[key] = row["chargedCpuNs"]
        else:
            raise ValueError("Invalid or duplicate ledger event")
    # A crashed watchdog's job is killed by the OS. Unreconciled CPU is charged
    # at the whole remaining authorization, never guessed from incomplete samples.
    return sum(charges.get(key, start["reservedCpuNs"])
               for key, start in starts.items() if start["phase"] not in SEPARATE)


def execute(args, remaining, stdout, stderr):
    t0 = time.monotonic_ns()
    report = {"status": "PASS", "pidBirthSamples": {}, "sumPeakSampledBytes": 0,
              "conservativeSumPeakBytes": 0, "samples": 0, "maxGapMs": 0,
              "workerExitCode": None, "jobProcessesStarted": 0, "jobCpuNs": 0,
              "watchdogCpuNs": 0, "workerPid": None}
    job = None
    previous = t0
    try:
        job = Job()
        with open(os.devnull, "rb") as stdin:
            job.launch(args.command, stdin, stdout, stderr)
        report["workerPid"] = job.pid
        report["workerBirthFiletime"] = job.birth
        while True:
            observed = time.monotonic_ns()
            report["maxGapMs"] = max(report["maxGapMs"], (observed - previous) / 1e6)
            previous = observed
            report["samples"] += 1
            _, watchdog_ws, watchdog_peak = snapshot(_winapi.GetCurrentProcess())
            process_sum = 0
            for pid in job.pids():
                generation = job.sample_generation(pid)
                if generation is None:
                    continue
                birth, working_set, peak = generation
                key = f"{pid}:{birth}"
                peaks = report["pidBirthSamples"]
                peaks[key] = max(peaks.get(key, 0), peak)
                process_sum += working_set
            account = job.accounting()
            report["sumPeakSampledBytes"] = max(report["sumPeakSampledBytes"], process_sum + watchdog_ws)
            report["conservativeSumPeakBytes"] = max(report["conservativeSumPeakBytes"], process_sum + watchdog_peak)
            report["watchdogLifetimePeakBytes"] = watchdog_peak
            job_ns = (account.kernel + account.user) * 100
            if report["conservativeSumPeakBytes"] > args.limit_mib * 1024**2:
                report["status"] = "RESOURCE_LIMIT_EXCEEDED"
            elif observed - t0 >= args.timeout * 1e9:
                report["status"] = "TIME_LIMIT_EXCEEDED"
            elif remaining is not None and job_ns + time.process_time_ns() + GUARD_NS >= remaining:
                report["status"] = "CPU_LIMIT_STOP"
            if report["status"] != "PASS":
                job.kill()
                break
            if account.active == 0:
                break
            time.sleep(POLL_SECONDS)
    except BaseException:
        report["status"] = "MONITOR_ERROR"
        report["error"] = traceback.format_exc()
        if job:
            job.kill()
    finally:
        if job:
            try:
                deadline = time.monotonic() + 3
                while job.accounting().active and time.monotonic() < deadline:
                    time.sleep(.01)
                total = job.accounting()
                report["jobProcessesStarted"] = total.total
                report["jobProcessesStillActive"] = total.active
                report["jobCpuNs"] = (total.user + total.kernel) * 100
                if total.active:
                    report["status"] = "ACCOUNTING_INCOMPLETE"
                if job.process:
                    report["workerExitCode"] = _winapi.GetExitCodeProcess(job.process)
            finally:
                job.dispose()
        report["watchdogCpuNs"] = time.process_time_ns()
        report["wallSeconds"] = (time.monotonic_ns() - t0) / 1e9
    if report["status"] == "PASS" and report["workerExitCode"] != 0:
        report["status"] = "WORKER_FAILED"
    return report


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--phase", choices=PHASES, required=True)
    parser.add_argument("--report", type=Path, required=True)
    parser.add_argument("--timeout", type=float, required=True)
    parser.add_argument("--limit-mib", type=int, help="May only reduce the phase cap, e.g. for a negative fixture.")
    parser.add_argument("--ledger-dir", type=Path, default=DEFAULT_LEDGER)
    parser.add_argument("command", nargs=argparse.REMAINDER)
    args = parser.parse_args()
    if args.command[:1] == ["--"]:
        args.command.pop(0)
    default_limit = 2048 if args.phase == "build" else 512
    if args.limit_mib is None:
        args.limit_mib = default_limit
    if not args.command or not math.isfinite(args.timeout) or args.timeout <= 0 or not 0 < args.limit_mib <= default_limit:
        parser.error("Require an executable, positive finite timeout and an allowed memory limit")
    args.report = args.report.resolve()
    args.report.parent.mkdir(parents=True, exist_ok=True)
    stdout_path = Path(str(args.report) + ".stdout.txt")
    stderr_path = Path(str(args.report) + ".stderr.txt")
    for path in [args.report, stdout_path, stderr_path]:
        if path.exists():
            raise FileExistsError(path)

    with exclusive_ledger(args.ledger_dir) as ledger:
        spent = prior_usage(ledger)
        remaining = None if args.phase in SEPARATE else max(0, CAP_NS - spent)
        if remaining is not None and remaining <= GUARD_NS + time.process_time_ns():
            raise RuntimeError("Experimental CPU authorization exhausted or reserved by an interrupted invocation")
        run_id = uuid.uuid4().hex
        start = {"event": "start", "id": run_id, "phase": args.phase, "utcNs": time.time_ns(),
                 "report": str(args.report), "reservedCpuNs": remaining or 0}
        with stdout_path.open("xb") as stdout, stderr_path.open("xb") as stderr:
            append(ledger, start)
            report = execute(args, remaining, stdout, stderr)
        report.update(version="L2L-job-pid-birth-v1", id=run_id, phase=args.phase,
                      command=args.command, cwd=os.getcwd(), timeoutSeconds=args.timeout, limitMiB=args.limit_mib,
                      experimentCpuBeforeNs=spent, experimentCpuCapNs=CAP_NS, ledger=str(args.ledger_dir.resolve()),
                      memoryMethod="25 ms sampled job working-set sum plus watchdog lifetime peak; OS membership and aggregate job CPU include terminated descendants. Working set is not OS hard-capped.")
        # Round upward and charge a 100 ms finalization allowance. An interrupted
        # accounting query keeps the entire reservation. Actual CPU is also reported.
        report["watchdogCpuNs"] = time.process_time_ns()
        measured_ns = report["jobCpuNs"] + report["watchdogCpuNs"]
        charge = (math.ceil(measured_ns / 1e8) + 1) * 100_000_000
        if report["status"] in {"MONITOR_ERROR", "ACCOUNTING_INCOMPLETE"} and remaining is not None:
            # A failed launch before any worker could run has known zero job CPU.
            if report["workerPid"] is not None and report.get("jobProcessesStillActive", 1):
                charge = remaining
        if remaining is not None and charge > remaining:
            report["status"] = "CPU_LIMIT_EXCEEDED"
        report["chargedCpuNs"] = charge
        report["experimentCpuAfterNs"] = spent + (charge if remaining is not None else 0)
        encoded = (json.dumps(report, indent=2, allow_nan=False) + "\n").encode("utf-8")
        with args.report.open("xb") as report_file:
            report_file.write(encoded)
            flush(report_file)
        append(ledger, {"event": "end", "id": run_id, "phase": args.phase, "status": report["status"],
                        "utcNs": time.time_ns(), "chargedCpuNs": charge,
                        "reportSha256": hashlib.sha256(encoded).hexdigest()})
    print(json.dumps({k: report[k] for k in ["status", "workerExitCode", "jobCpuNs", "chargedCpuNs",
                                              "conservativeSumPeakBytes", "experimentCpuAfterNs"]}))
    return 0 if report["status"] == "PASS" else 1


if __name__ == "__main__":
    sys.exit(main())
