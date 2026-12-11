"""Verify frozen bundle bytes, their full inventory and the working-tree inputs."""
import argparse
import base64
import gzip
import hashlib
import json
from pathlib import Path, PurePosixPath


def safe_path(root, name):
    value = PurePosixPath(name)
    if value.is_absolute() or not value.parts or "\\" in name or ":" in name or ".." in value.parts:
        raise ValueError(f"Invalid artifact path {name!r}")
    path = root.joinpath(*value.parts).resolve()
    if not path.is_relative_to(root):
        raise ValueError(f"Artifact escaped root {name!r}")
    return path


def check_file(path, expectation):
    with path.open("rb") as stream:
        digest = hashlib.file_digest(stream, "sha256").hexdigest()
    if digest != expectation["sha256"] or path.stat().st_size != expectation["bytes"]:
        raise ValueError(f"Artifact hash or length mismatch: {path}")


def verify(root, manifest_path, original_repo=None):
    root = root.resolve()
    manifest = json.loads(manifest_path.read_bytes())
    expected = {item["path"]: item for item in manifest["files"]}
    if not expected or len(expected) != len(manifest["files"]):
        raise ValueError("Empty or duplicated frozen artifact inventory")
    archives = manifest["bundles"]
    names = {PurePosixPath(bundle["path"]).name for bundle in archives}
    if len(archives) != 2 or names != {"source.jsonl.gz", "binaries.jsonl.gz"}:
        raise ValueError("Expected exactly one source and one binary bundle")
    seen = set()
    counts = {}
    historical = 0
    for archive in archives:
        path = safe_path(root, archive["path"])
        check_file(path, archive)
        count = 0
        with gzip.open(path, "rb") as bundle:
            for line in bundle:
                row = json.loads(line)
                name = row["path"]
                meta = expected.get(name)
                if name in seen or meta is None or (row["bytes"], row["sha256"]) != (meta["bytes"], meta["sha256"]):
                    raise ValueError(f"Unexpected or duplicate bundled artifact: {name}")
                decoded = base64.b64decode(row["base64"], validate=True)
                if len(decoded) != row["bytes"] or hashlib.sha256(decoded).hexdigest() != row["sha256"]:
                    raise ValueError(f"Corrupt bundled payload: {name}")
                current = safe_path(root, name)
                check_file(current, meta)
                if original_repo is not None and name.startswith("deps/Anam.Engine/"):
                    original_path = "src/" + name.removeprefix("deps/")
                    check_file(safe_path(original_repo.resolve(), original_path), meta)
                    historical += 1
                seen.add(name)
                count += 1
        if not count:
            raise ValueError("Empty bundle")
        counts[path.name] = count
    if seen != set(expected):
        raise ValueError(f"Unbundled artifacts: {set(expected) - seen}")
    if original_repo is not None and historical == 0:
        raise ValueError("No historical Engine inputs to verify")
    return {"status": "PASS", "bundleCounts": counts, "uniqueFrozenFiles": len(seen),
            "historicalEngineFilesCompared": historical,
            "manifestSha256": hashlib.sha256(manifest_path.read_bytes()).hexdigest()}


if __name__ == "__main__":
    cli = argparse.ArgumentParser(description=__doc__)
    cli.add_argument("root", type=Path)
    cli.add_argument("manifest", type=Path)
    cli.add_argument("--original-repo", type=Path)
    args = cli.parse_args()
    print(json.dumps(verify(args.root, args.manifest, args.original_repo)))
