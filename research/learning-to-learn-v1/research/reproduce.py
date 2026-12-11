"""Run exact-binary reproduction in fresh output and compare the complete evidence."""
import os
from pathlib import Path
import subprocess
import sys

root = Path(__file__).resolve().parents[1]
new = Path(sys.argv[1]).resolve()
evidence = Path(sys.argv[2]).resolve() if len(sys.argv) > 2 else root / "runs/confirmation-main"
new.mkdir(exist_ok=False, parents=True)
ledger = new / "resource-ledger"
plan = root / "plans/confirmation-v1.json"
binary = root / "src/Anam.L2L/bin/Release/net10.0/Anam.L2L.dll"
env = dict(os.environ, DOTNET_gcServer="0", DOTNET_GCHeapHardLimit="0x10000000")

def measured(phase, name, seconds, command):
    args = [sys.executable, "-B", str(root / "tools/meter.py"), "--phase", phase,
            "--report", str(new / (name + ".json")), "--timeout", str(seconds),
            "--ledger-dir", str(ledger), "--", *map(str, command)]
    subprocess.run(args, cwd=root, env=env, check=True, timeout=seconds+30)

verify = [sys.executable, "-B", root / "tools/verify_freeze.py", root, root / "freeze/v1/manifest.json"]
measured("analysis", "frozen-inputs-before", 120, verify)
measured("replay", "replay-worker", 300, ["dotnet", binary, "run", plan, new / "payloads"])
measured("analysis", "trace-audit", 300, [sys.executable, "-B", root / "research/verify_run.py",
         plan, evidence, "--replay", new / "payloads", "--out", new / "replay-verification.json"])
measured("analysis", "paired-inference", 120, ["node", root / "research/statistics.cjs",
         plan, new / "payloads/histories.jsonl", new / "inference.json"])
measured("analysis", "frozen-inputs-after", 120, verify)
