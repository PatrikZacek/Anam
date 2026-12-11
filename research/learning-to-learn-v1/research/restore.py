"""Restore frozen source and executable bundles only into a new directory."""
import base64
import gzip
import hashlib
import json
import sys
from pathlib import Path

root, destination = map(lambda a: Path(a).resolve(), sys.argv[1:])
sys.path.insert(0, str(root / "tools"))
from verify_freeze import safe_path, check_file

manifest = json.loads((root / "freeze/v1/manifest.json").read_bytes())
destination.mkdir(parents=True, exist_ok=False)
for archive in manifest["bundles"]:
    bundle = safe_path(root, archive["path"])
    check_file(bundle, archive)
    with gzip.open(bundle, "rb") as reader:
        for line in reader:
            row = json.loads(line)
            raw = base64.b64decode(row["base64"], validate=True)
            if len(raw) != row["bytes"] or hashlib.sha256(raw).hexdigest() != row["sha256"]:
                raise ValueError("Invalid frozen payload")
            target = safe_path(destination, row["path"])
            target.parent.mkdir(parents=True, exist_ok=True)
            with target.open("xb") as f:
                f.write(raw)
            check_file(target, row)
print("Restored frozen files", destination)
