"""Publish immutable files additively to the registered ANAM research directory."""
import argparse
import hashlib
import json
import os
from pathlib import Path
import shutil
import uuid

from verify_freeze import safe_path, verify


REPOSITORY = Path("D:/02_DEV/GIT/Anam")
DESTINATION = REPOSITORY / "research" / "learning-to-learn-v1"


def digest(path):
    with path.open("rb") as stream:
        return hashlib.file_digest(stream, "sha256").hexdigest()


def complete_campaign_ledger(root):
    events = root / "engineering" / "resource-ledger" / "events.jsonl"
    starts = set()
    ends = set()
    with events.open(encoding="utf-8") as stream:
        for line in stream:
            row = json.loads(line)
            collection = starts if row["event"] == "start" else ends if row["event"] == "end" else None
            if collection is None or row["id"] in collection:
                raise ValueError("Malformed campaign resource ledger")
            collection.add(row["id"])
    if starts != ends:
        raise ValueError("Open campaign resource reservation. Meter the final publication with a separate ledger.")


def final_paths(root, current_report):
    omitted = set()
    if current_report:
        current = current_report.resolve()
        omitted.update([current, Path(str(current) + ".stdout.txt"), Path(str(current) + ".stderr.txt")])
    complete_campaign_ledger(root)
    for folder, dirs, files in os.walk(root):
        here = Path(folder)
        for name in dirs[:]:
            child = here / name
            if child.is_symlink() or os.path.isjunction(child):
                raise ValueError(f"Directory link in publication input: {child}")
            if name in {"obj", "__pycache__", ".git"}:
                dirs.remove(name)
            elif name == "bin" and child != root / "src" / "Anam.L2L" / "bin":
                dirs.remove(name)
            elif here == root / "src" / "Anam.L2L" / "bin" and name != "Release":
                dirs.remove(name)
        for name in files:
            file = here / name
            if file.is_symlink():
                raise ValueError(f"File link in publication input: {file}")
            if file not in omitted and name != "mutex" and file.suffix != ".pyc":
                yield file.relative_to(root).as_posix()


def publish(root, destination, names, dry_run=False):
    source = {}
    existing = 0
    missing = []
    for name in sorted(names):
        if name in source:
            raise ValueError(f"Duplicate publication path: {name}")
        path = safe_path(root, name)
        dest = safe_path(destination, name)
        if dest != destination.joinpath(*name.split("/")):
            raise ValueError(f"Destination traverses a link: {name}")
        source[name] = digest(path)
        if dest.exists():
            if digest(dest) != source[name]:
                raise ValueError(f"Existing destination differs: {name}")
            existing += 1
        else:
            missing.append(name)

    if not dry_run:
        for name in missing:
            path, dest = safe_path(root, name), safe_path(destination, name)
            dest.parent.mkdir(parents=True, exist_ok=True)
            if dest.parent.resolve() != dest.parent:
                raise ValueError(f"Destination parent changed: {name}")
            temporary = dest.with_name(dest.name + "." + uuid.uuid4().hex + ".partial")
            with path.open("rb") as original, temporary.open("xb") as copy:
                shutil.copyfileobj(original, copy, length=1024**2)
                copy.flush()
                os.fsync(copy.fileno())
            try:
                if digest(temporary) != source[name]:
                    raise ValueError(f"Source changed during publication: {name}")
                try:
                    # On Windows rename is atomic and fails if the target exists.
                    os.rename(temporary, dest)
                except FileExistsError:
                    if digest(dest) != source[name]:
                        raise
            finally:
                temporary.unlink(missing_ok=True)
        for name, expected in source.items():
            if digest(safe_path(destination, name)) != expected:
                raise ValueError(f"Failed final publication verification: {name}")

    inventory = hashlib.sha256()
    for name, fingerprint in source.items():
        inventory.update(f"{name}\0{fingerprint}\n".encode())
    return {"status": "DRY_RUN" if dry_run else "PUBLISHED", "destination": str(destination),
            "files": len(source), "existingIdentical": existing, "missingAtPreflight": len(missing),
            "inventorySha256": inventory.hexdigest()}


def main():
    cli = argparse.ArgumentParser(description=__doc__)
    cli.add_argument("mode", choices=["freeze", "final"])
    cli.add_argument("root", type=Path)
    cli.add_argument("--manifest", type=Path)
    cli.add_argument("--current-report", type=Path)
    cli.add_argument("--dry-run", action="store_true")
    args = cli.parse_args()
    root = args.root.resolve()
    dest = DESTINATION.resolve()
    if os.name != "nt" or dest != DESTINATION or root.name.lower() != "l2l" or dest.is_relative_to(root):
        raise ValueError("Expected the Windows staging tree l2l and the registered ANAM destination")
    if args.mode == "freeze":
        if not args.manifest or args.current_report:
            cli.error("Freeze requires --manifest and takes its inventory solely from that freeze")
        manifest = args.manifest.resolve()
        if not manifest.is_relative_to(root):
            raise ValueError("Freeze manifest outside staged research tree")
        verify(root, manifest, REPOSITORY)
        data = json.loads(manifest.read_bytes())
        names = [item["path"] for item in data["files"] + data["bundles"]]
        names.append(manifest.relative_to(root).as_posix())
    else:
        if args.manifest:
            cli.error("Final publication uses the complete staged evidence tree")
        names = final_paths(root, args.current_report)
    print(json.dumps(publish(root, dest, names, args.dry_run)))


if __name__ == "__main__":
    main()
