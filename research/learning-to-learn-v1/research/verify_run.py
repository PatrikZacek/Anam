"""Stream ANAM-L2L-01 evidence and independently reconstruct the complete registered workload."""

import argparse
import copy
import gzip
import hashlib
import json
from collections import Counter
from itertools import groupby
from pathlib import Path


PAYLOADS = ("started.json", "histories.jsonl", "traces.jsonl.gz", "vm-audit.jsonl.gz")


def require(condition, message):
    if not condition:
        raise ValueError(message)


def digest(path):
    with path.open("rb") as handle:
        return hashlib.file_digest(handle, "sha256").hexdigest()


def inventory(run, plan, plan_hash):
    manifest = json.loads((run / "manifest.json").read_bytes())
    start = json.loads((run / "started.json").read_bytes())
    require(start == {"version": 1, "panel": plan["panel"], "planSha256": plan_hash}, "wrong run identity")
    require(manifest["version"] == 1 and manifest["panel"] == plan["panel"]
            and manifest["planSha256"] == plan_hash, "wrong completed manifest")
    expected = (len(plan["histories"]), len(plan["configurations"]),
                sum(len(c["branches"]) for c in plan["configurations"]))
    require(tuple(manifest[k] for k in ("histories", "configurations", "branches")) == expected,
            "incomplete manifest workload")
    files = manifest["artifacts"]
    require(len(files) == len(PAYLOADS) and {r["name"] for r in files} == set(PAYLOADS),
            "incomplete or duplicated artifact list")
    for row in files:
        file = run / row["name"]
        require(file.stat().st_size == row["bytes"] and digest(file) == row["sha256"],
                "artifact length or digest mismatch: " + row["name"])
    return manifest


def uniform(key, count):
    for retry in range(1 << 32):
        h = hashlib.sha256((key + "\0" + str(retry)).encode("utf-8")).digest()
        word = int.from_bytes(h[:4], "little")
        if word < (2**32 // count) * count:
            return word % count
    raise ValueError("PRF rejection exhausted")


def events(history, phase, task):
    axis = history["axis"] ^ int(phase == "target" and history["mismatch"])
    root = "\0".join(("ANAM-L2L-01/v1", history["seed"], phase, str(task)))
    polarity = uniform(root + "\0polarity", 2)
    for position in range(12 if phase == "source" else 8):
        key = root + "\0" + str(position)
        cue = uniform(key + "\0cue", 4)
        flipped = uniform(key + "\0noise", 20) == 0
        bit = (cue >> (1 - axis)) & 1
        yield cue, bit ^ polarity ^ int(flipped), flipped, polarity, axis


def neutral(regulator):
    return dict(regulator=regulator, expertVotes=[0, 0], cueVotes=[0] * 4,
                expertPredictions=[0, 0], cue=0, prediction=0, pending=False)


def predict(state, cue, mode, bound):
    result = copy.deepcopy(state)
    result.update(cue=cue, pending=True)
    if mode in ("last", "accumulator"):
        answer = int(state["cueVotes"][cue] > 0)
    else:
        votes = state["expertVotes"]
        bits = (cue >> 1, cue & 1)
        predictions = [int((v > 0) ^ bit) if v else 0 for v, bit in zip(votes, bits)]
        result["expertPredictions"] = predictions
        if mode in ("axis0", "axis1"):
            axis = int(mode[-1])
        else:
            prior = {"symmetric": 0, "adaptive": state["regulator"], "fixed0": bound, "fixed1": -bound}[mode]
            axis = int(abs(votes[1]) > abs(votes[0]) + prior)
        answer = predictions[axis]
    result["prediction"] = answer
    return result


def step(vote, up, bound):
    return min(bound, max(-bound, vote + (1 if up else -1)))


def observe(state, outcome, mode, bound):
    result = copy.deepcopy(state)
    result["pending"] = False
    cue = state["cue"]
    if mode == "last":
        result["cueVotes"][cue] = 1 if outcome else -1
    elif mode == "accumulator":
        result["cueVotes"][cue] = step(state["cueVotes"][cue], outcome, 3)
    else:
        p, q = state["expertPredictions"]
        if mode == "adaptive" and p != q:
            result["regulator"] = step(state["regulator"], p == outcome, bound)
        result["expertVotes"] = [step(v, outcome != bit, 12)
                                 for v, bit in zip(state["expertVotes"], (cue >> 1, cue & 1))]
    return result


def kv(detail):
    return dict(x.split("=", 1) for x in detail.split(";"))


def owner_ram(state):
    data = [state["regulator"], *state["expertVotes"], *state["cueVotes"], *state["expertPredictions"],
            state["cue"], int(state["pending"]), state["cue"] >> 1, state["cue"] & 1]
    return bytes(v & 255 for v in data).ljust(256, b"\0")


def readout_ram(state):
    return bytes(16) + bytes([state["prediction"]]) + bytes(239)


class AuditTask:
    def __init__(self, audit, key, cloned):
        self.audit = audit
        self.key = key
        self.work = dict(auditRecords=0, instructions=0, deliveries=0, transmissions=0,
                         predictions=0, observations=0, clones=int(cloned))

    def rows_to(self, end):
        while self.work["auditRecords"] < end:
            entry = next(self.audit)
            require((entry["config"], entry["branch"], entry["phase"], entry["task"]) == self.key
                    and entry["index"] == self.work["auditRecords"], "VM task/row continuity")
            self.work["auditRecords"] += 1
            require(entry["row"]["success"], "failed substrate operation or VM fault")
            yield entry["row"]

    def initialize(self, work, programs, mode_key):
        setup = list(self.rows_to(work["auditRecords"]))
        if self.work["clones"]:
            require(not setup, "unexpected clone setup work")
        else:
            require([(r["actor"], r["operation"], r["target"]) for r in setup] ==
                    [(-1, "install", 0), (-1, "install", 1), (-1, "link-create", 1)],
                    "invalid VM setup")
            images = (setup[0]["after"], setup[1]["after"])
            require(all(0 < len(bytes.fromhex(image)) <= 4096 for image in images)
                    and programs.setdefault(mode_key, images) == images, "learner code or capacity drift")
        require(self.work == work, "initial work mismatch")

    def activation_group(self, recorded, before, expected, physical_input, prediction):
        local_before, local_after, messages, activations = [], [], [], []
        op_count = 0
        for row in self.rows_to(recorded["auditRecords"]):
            op, actor = row["operation"], row["actor"]
            if op == "instruction":
                require(actor in (0, 1) and row["instructionOffset"] >= 0, "VM instruction owner/PC")
                op_count += 1
                self.work["instructions"] += 1
            elif op == "activation":
                detail = kv(row["detail"])
                require(row["origin"] == "VM" and int(detail["instructions"]) == op_count <= 512
                        and op_count > 0 and not detail["fault"], "activation accounting/budget")
                op_count = 0
                activations.append((actor, int(detail["input"])))
                self.work["deliveries"] += 1
            elif op == "send-v2":
                self.work["transmissions"] += 1
                messages.append(("send", actor, row["target"], int(kv(row["detail"])["payload"])))
            elif op == "input-v2":
                messages.append(("input", actor, row["target"], int(kv(row["detail"])["payload"])))
            elif op == "local-before":
                local_before.append((actor, bytes.fromhex(row["before"])))
            elif op == "local-after":
                local_after.append((actor, bytes.fromhex(row["after"])))
            else:
                require(op == "envelope-v2", "unexpected control, write or operation: " + op)
        expect_messages = [("input", 255, 0, physical_input)]
        expect_activations = [(0, physical_input)]
        expect_before = [(0, owner_ram(before))]
        expect_after = [(0, owner_ram(expected))]
        if prediction:
            answer = expected["prediction"]
            expect_messages.append(("send", 0, 1, answer))
            expect_activations.append((1, answer))
            expect_before.append((1, readout_ram(before)))
            expect_after.append((1, readout_ram(expected)))
        self.work["predictions" if prediction else "observations"] += 1
        require(op_count == 0 and self.work == recorded and expect_messages == messages
                and expect_activations == activations and local_before == expect_before
                and local_after == expect_after, "physical inputs, response stream, RAM origin or costs differ")


def pop_trace(rows, kind, key=None):
    row = next(rows)
    require(row["type"] == kind, "missing or reordered trace event " + kind)
    data = row["payload"]
    if key is not None:
        require((data.get("config", data.get("id")), data.get("branch"), data["phase"], data["task"]) == key,
                "trace task identity mismatch")
    return data


def verify_history(plan, h, summary, traces, audited, programs):
    require(all(summary[k] == h[k] for k in ("id", "seed", "axis", "mismatch")), "summary history identity")
    count = 0

    def checked_rows():
        nonlocal count
        for row in traces:
            require(row["index"] == count, "noncontiguous trace index")
            count += 1
            yield row

    rows = checked_rows()
    start = pop_trace(rows, "historyStart")
    require(start == dict(seed=h["seed"], sourceAxis=h["axis"], targetAxis=h["axis"] ^ int(h["mismatch"]),
                          mismatch=h["mismatch"]), "source or target stratum")
    total = Counter()
    peak = 0
    sources, branches = iter(summary["sources"]), iter(summary["branches"])
    for c in plan["configurations"]:
        cid, mode, bound = c["id"], c["mode"], c["bound"]
        acquired = None
        source_fingerprint = None
        resident_parent = 0
        for branch in [None, *c["branches"]]:
            phase = "target" if branch else "source"
            bid = branch["id"] if branch else None
            scores = []
            position_errors = [0] * (8 if branch else 12)
            subtotal = Counter()
            changes = 0
            source_state = acquired
            for task in range(4):
                key = (cid, bid, phase, task)
                initial = not branch and not task
                transfer = pop_trace(rows, "initialization" if initial else "intervention", key)
                if initial:
                    require(transfer["mode"] == mode and transfer["bound"] == bound, "initial mode")
                    state = neutral(0)
                else:
                    retain = branch["retainRegulator"] if branch else True
                    require(transfer["retainRegulator"] == retain and transfer["sourceState"] == source_state,
                            "fork used the wrong source or intervention")
                    state = neutral(source_state["regulator"] if retain else 0)
                    if branch:
                        require(transfer["sourceFingerprint"] == source_fingerprint, "wrong common target parent")
                require(transfer["state"] == state and len(transfer["fingerprint"]) == 64, "uncleared transfer state")
                vm = AuditTask(audited, key, not initial)
                vm.initialize(transfer["work"], programs, (mode, bound))
                errors = 0
                for j, (cue, outcome, flipped, polarity, axis) in enumerate(events(h, phase, task)):
                    decision = pop_trace(rows, "prediction", key)
                    expected = predict(state, cue, mode, bound)
                    require(decision["before"] == state and decision["observation"] == cue and
                            decision["position"] == j and decision["decision"] == expected and
                            decision["prediction"] == expected["prediction"], "pre-outcome prediction or update rule")
                    vm.activation_group(decision["work"], state, expected, cue, True)
                    observation = pop_trace(rows, "observation", key)
                    state = observe(expected, outcome, mode, bound)
                    require((observation["position"], observation["observation"], observation["flipped"],
                             observation["polarity"], observation["axis"], observation["after"])
                            == (j, outcome, flipped, polarity, axis, state), "observation seed/ordering/state")
                    vm.activation_group(observation["work"], expected, state, outcome + 4, False)
                    missed = int(expected["prediction"] != outcome)
                    errors += missed
                    position_errors[j] += missed
                    changes += state["regulator"] != expected["regulator"]
                scores.append(errors)
                peak = max(peak, resident_parent + vm.work["auditRecords"])
                if not branch:
                    source_state = acquired = state
                    resident_parent += vm.work["auditRecords"]
                subtotal.update(vm.work)
            s = next(branches if branch else sources)
            require(s["configuration"] == cid and s["mode"] == mode and s["taskErrors"] == scores
                    and s["errors"] == sum(scores) and s["n"] == len(position_errors) * 4
                    and s["regulatorChanges"] == changes and s["work"] == dict(subtotal), "summary discrepancy")
            if branch:
                require(s["id"] == bid and s["retainRegulator"] == branch["retainRegulator"] and
                        s["initialRegulator"] == (acquired["regulator"] if branch["retainRegulator"] else 0)
                        and s["positionErrors"] == position_errors, "branch scores or intervention")
            else:
                require(s["bound"] == bound and s["regulator"] == acquired["regulator"], "source regulator")
                source_fingerprint = s["sourceFingerprint"]
            total.update(subtotal)
    terminal = pop_trace(rows, "historyCompleted")
    require(next(rows, None) is None and next(audited, None) is None and next(sources, None) is None
            and next(branches, None) is None, "unregistered extra evidence or cases")
    require(terminal["work"] == dict(total) == summary["work"] and terminal["peakResidentAudit"] == peak
            and summary["peakResidentAudit"] == peak and summary["traceRows"] == count
            and terminal["branches"] == len(summary["branches"]), "incomplete history accounting")
    combined = total["auditRecords"] + count
    require(combined == summary["auditAndEvidence"] and combined <= plan.get("traceCap", 320000)
            and peak <= plan.get("vmAuditCap", 160000) and total["instructions"] <= plan.get("instructionCap", 2000000)
            and total["deliveries"] <= plan.get("deliveryCap", 8192), "history exceeds registered resources")
    return total


def history_groups(stream):
    return groupby(map(json.loads, stream), key=lambda row: row["history"])


def scan(run, plan, programs):
    result = Counter()
    with (run / "histories.jsonl").open("rb") as summaries, gzip.open(run / "traces.jsonl.gz", "rb") as logs, \
            gzip.open(run / "vm-audit.jsonl.gz", "rb") as vm:
        rows = map(json.loads, summaries)
        traces, audits = history_groups(logs), history_groups(vm)
        for h in plan["histories"]:
            ht, trace = next(traces)
            hv, audit = next(audits)
            require(ht == hv == h["id"], "missing, repeated or reordered history")
            result.update(verify_history(plan, h, next(rows), trace, audit, programs))
        require(next(rows, None) is None and next(traces, None) is None and next(audits, None) is None,
                "extra history after plan completion")
    return result


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("plan", type=Path)
    parser.add_argument("run", type=Path)
    parser.add_argument("--replay", type=Path)
    parser.add_argument("--stress-histories", type=int, default=0)
    parser.add_argument("--out", type=Path)
    args = parser.parse_args()
    plan_hash = digest(args.plan)
    plan = json.loads(args.plan.read_bytes())
    hs = plan["histories"]
    ids, seeds = [h["id"] for h in hs], [h["seed"] for h in hs]
    require(hs and len(set(ids)) == len(set(seeds)) == len(hs), "duplicate or missing history units")
    inventory(args.run, plan, plan_hash)
    if args.replay:
        require(args.run.resolve() != args.replay.resolve(), "replay points to the same run")
        inventory(args.replay, plan, plan_hash)
        for name in (*PAYLOADS, "manifest.json"):
            require(digest(args.run / name) == digest(args.replay / name), "independent replay mismatch " + name)
    reads, tally, programs = 0, Counter(), {}
    while reads < max(len(hs), args.stress_histories):
        tally.update(scan(args.run, plan, programs))
        reads += len(hs)
    result = dict(verified=True, panel=plan["panel"], planSha256=plan_hash, uniqueHistories=len(hs),
                  historyReads=reads, replayPayloadsMatched=(len(PAYLOADS) + 1 if args.replay else 0),
                  scansWork=dict(tally))
    encoded = json.dumps(result, separators=(",", ":")) + "\n"
    if args.out:
        with args.out.open("x", encoding="utf-8", newline="\n") as handle:
            handle.write(encoded)
    print(encoded, end="")


if __name__ == "__main__":
    main()
