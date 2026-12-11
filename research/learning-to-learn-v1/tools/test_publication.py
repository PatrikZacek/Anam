"""Exercise publication and frozen bundle checks entirely inside a fresh fixture."""
import base64
import gzip
import hashlib
import json
from pathlib import Path
import sys

from publish import publish
from verify_freeze import verify


def check(output):
    output.mkdir(parents=True, exist_ok=False)
    src = output.resolve() / "src"
    dest = output.resolve() / "dest"
    src.mkdir()
    meta = {"files": [], "bundles": []}
    for group, filename, payload in [("source", "example.txt", b"source"), ("binaries", "example.bin", b"bin")]:
        row = {"path": filename, "bytes": len(payload), "sha256": hashlib.sha256(payload).hexdigest()}
        (src / filename).write_bytes(payload)
        archive = src / (group + ".jsonl.gz")
        with gzip.open(archive, "wb") as stream:
            stream.write(json.dumps(dict(**row, base64=base64.b64encode(payload).decode())).encode() + b"\n")
        meta["files"].append(row)
        meta["bundles"].append({"path": archive.name, "bytes": archive.stat().st_size,
                                "sha256": hashlib.sha256(archive.read_bytes()).hexdigest()})
    manifest = src / "manifest.json"
    manifest.write_text(json.dumps(meta), encoding="utf-8")
    valid = verify(src, manifest)
    names = [e["path"] for e in meta["files"] + meta["bundles"]] + ["manifest.json"]
    assert publish(src, dest, names, True)["missingAtPreflight"] == 5 and not dest.exists()
    assert publish(src, dest, names)["missingAtPreflight"] == 5
    assert publish(src, dest, names)["existingIdentical"] == 5
    # A newly proposed file sorts first. Complete preflight must find the later
    # unequal file and stop before creating even this first destination.
    (src / "a.txt").write_bytes(b"later evidence")
    (dest / "example.txt").write_bytes(b"unrelated prior content")
    try:
        publish(src, dest, names + ["a.txt"])
    except ValueError as error:
        assert "Existing destination differs" in str(error)
    else:
        raise AssertionError("Unequal existing evidence accepted")
    assert not (dest / "a.txt").exists() and (dest / "example.txt").read_bytes() == b"unrelated prior content"
    (src / "source.jsonl.gz").write_bytes(b"damaged")
    try:
        verify(src, manifest)
    except ValueError as error:
        assert "hash or length mismatch" in str(error)
    else:
        raise AssertionError("Corrupt archive accepted")
    try:
        publish(src, dest, ["../outside"])
    except ValueError as error:
        assert "Invalid artifact path" in str(error)
    else:
        raise AssertionError("Path traversal accepted")
    print(json.dumps({"status": "PASS", "bundle": valid, "freshOnly": True, "identicalRetry": True,
                      "unequalPreflight": True, "corruptArchiveRejected": True, "traversalRejected": True}))


if __name__ == "__main__":
    check(Path(sys.argv[1]))
