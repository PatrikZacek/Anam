"""Join the frozen decisions to the completed scientific, engineering and preservation evidence."""
import hashlib
import json
import re
import subprocess
import sys
from pathlib import Path

root = Path(sys.argv[1]).resolve()
repo = Path(sys.argv[2]).resolve()
sys.path.insert(0, str(root / "tools"))
from publish import final_paths
from resource_summary import summarize
from verify_freeze import verify

def read(name):
    return json.loads((root / name).read_bytes())

def save(name, data):
    with (root / name).open("x", encoding="utf-8", newline="\n") as stream:
        json.dump(data, stream, indent=2, allow_nan=False)
        stream.write("\n")

def require(ok, message):
    if not ok:
        raise ValueError(message)

def git(*args):
    return subprocess.check_output(["git", "-c", "safe.directory="+repo.as_posix(), "-C", repo, *args])

commit = "fc0b32aed4bb2e7ea1d9f0c7f79f422cb6e75bf4"
require(git("branch","--show-current").decode().strip() == "research/learning-to-learn-v1", "branch")
require(git("merge-base", "--is-ancestor", commit, "HEAD") == b"", "freeze ancestry")
registered = "research/learning-to-learn-v1/"
freeze = "freeze/v1/manifest.json"
require(git("show",commit+":"+registered+freeze) == (root / freeze).read_bytes(), "commit differs")
frozen = verify(root,root/freeze,repo)
ancestral = (root/"docs/historical-git-status.txt").read_text(encoding="utf-8-sig").splitlines()
status = git("status","--porcelain=v1","--untracked-files=all").decode().splitlines()
old = [row for row in status if not row[3:].startswith(registered)]
require(ancestral == old, "Pre-existing Git changes differ")
count = len(read("evidence/historical-preimages.json")["files"])
require((root/"resources/historical-verification.json.stdout.txt").read_text().strip() ==
        f"Verified {count} entries", "Missing preservation check")
summary = summarize(root / "engineering/resource-ledger")
require(not summary["unreconciledInvocations"] and
        summary["experimentalChargedCpuNs"] <= summary["experimentalLimitNs"], "CPU ledger")
for phase, record in summary["phases"].items():
    require(record["maxProcessSumBytes"] <= (2048 if phase == "build" else 512)*2**20, "Memory ceiling")
    if phase != "build":
        require(set(record["statusCounts"]) == {"PASS"}, "Unresolved process failure")
require(summary["phases"]["build"]["statusCounts"].get("PASS",0) >= 1, "No successful build")
acceptance = read("evidence/acceptance.json")
require(acceptance["bothPracticalAndStatisticalGatesPass"] and all(
    test["pass"] for test in acceptance["tests"]), "Statistical gates")
causal = acceptance["firstTargetOpportunity"]
require(causal["equalPhysicalCuesAndResponses"] == causal["targets"] == 384 and
        causal["divergentLaterPredictionsAB"] > 0, "Causal gates")
require(read("evidence/confirmation-verified.json")["replayPayloadsMatched"] == 5, "Replay gate")
links = re.findall(r"\]\(([^)]+)\)", (root/"REPORT.md").read_text(encoding="utf-8"))
require(all((root/name).is_file() for name in links), "Missing linked deliverable")
save("evidence/campaign-resources.json", summary)
data = {"decision":"LEARNING_TO_LEARN_GOAL_MET","scope":"Matched feature relevance in fresh noisy two-bit polarity tasks",
        "freezeCommit":commit, "freeze":frozen, "historicalFilesVerified":count,
        "preexistingGitStatusEntriesPreserved":len(old), "acceptedHistories":acceptance["confirmedHistories"],
        "experimentalChargedCpuSeconds":summary["experimentalChargedCpuNs"]/1e9,
        "report":"REPORT.md","evidence":"evidence/acceptance.json","files":[]}
for name in sorted(final_paths(root, None)):
    path = root / name
    with path.open("rb") as stream:
        digest = hashlib.file_digest(stream,"sha256").hexdigest()
    data["files"].append(dict(path=name,bytes=path.stat().st_size,sha256=digest))
save("MANIFEST.json",data)
print(json.dumps({k:v for k,v in data.items() if k not in ("files","freeze")},indent=2))
