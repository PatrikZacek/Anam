"""Independent paired inference, state-transfer, learning-curve and cost audit for ANAM-L2L-01."""

import argparse
import gzip
import hashlib
import hmac
import json
import math
from collections import Counter, defaultdict
from fractions import Fraction
from pathlib import Path
from statistics import mean

from verify_run import digest, inventory, require


ARMS = "ABC"


def load(path):
    return json.loads(path.read_bytes())


def check_plan(primary, development, selected):
    require(selected["selection"]["meetsDevPointGate"], "Development point gate was not reached")
    dev_configs = {c["id"]: c for c in development["configurations"]}
    candidate = dev_configs[selected["selection"]["candidate"]]
    fixed = dev_configs[selected["selection"]["reference"]]
    require(candidate["mode"] == "adaptive" and fixed["mode"] != "adaptive", "Incorrect selected modes")

    def arms(configs, expected_candidate, expected_fixed):
        match = lambda c, expected: (c["mode"], c["bound"]) == (expected["mode"], expected["bound"])
        adaptive, = [c for c in configs if match(c, expected_candidate)]
        reference, = [c for c in configs if match(c, expected_fixed)]
        experienced, = [b for b in adaptive["branches"] if b["retainRegulator"]]
        reset, = [b for b in adaptive["branches"] if not b["retainRegulator"]]
        control, = reference["branches"]
        return dict(A=experienced["id"], B=reset["id"], C=control["id"]), (adaptive["id"], reference["id"])

    fimap, ficonf = arms(primary["configurations"], candidate, fixed)
    require(len(primary["configurations"]) == 2 and fimap == dict(A="A", B="B", C="C"),
            "Unexpected final branch design")
    deid = {h["id"] for h in development["histories"]}
    deseeds = {h["seed"] for h in development["histories"]}
    final = primary["histories"]
    require(len(final) == 96 and Counter(h["axis"] for h in final) == {0: 48, 1: 48}, "Final sample size or strata")
    require(all(not h["mismatch"] and h["id"] not in deid and h["seed"] not in deseeds for h in final)
            and len(set(h["seed"] for h in final)) == len(final) == len(set(h["id"] for h in final)),
            "Final panel includes repeated or exposed histories")
    require(all(any(h["axis"] == a for h in final) for a in (0, 1)), "Missing final stratum")
    return (fimap, ficonf), arms(development["configurations"], candidate, fixed)


def confirm_seed_commitment(plan_path, histories):
    directory = plan_path.parent
    commitment = load(directory / "confirmation-key.json")
    key = commitment["key"]
    require(commitment["hmac"] == "sha256" and commitment["domain"] == "confirm-v1" and
            len(key) == 64 and len(bytes.fromhex(key)) == 32, "Incorrect prospective seed commitment")
    for i, h in enumerate(histories, 1):
        expected = hmac.new(key.encode("ascii"), h["id"].encode("utf-8"), hashlib.sha256).hexdigest()
        require(h["id"] == f"confirm-v1-{i:03d}" and h["axis"] == (i-1) % 2 and
                h["seed"] == expected, "History does not derive from the frozen fresh key")
    known_seeds = {h["seed"] for h in histories}
    known_ids = {h["id"] for h in histories}
    for name in ("stress.json", "selected-engineering.json"):
        previous = load(directory / name)["histories"]
        require(all(h["seed"] not in known_seeds and h["id"] not in known_ids for h in previous),
                "Reused engineering seed or history identifier")


def first_events(run, branches, histories):
    canonical = {bid: a for a, bid in branches.items()}
    seen = defaultdict(dict)
    later = defaultdict(dict)
    with gzip.open(run / "traces.jsonl.gz", "rb") as stream:
        for line in stream:
            r = json.loads(line)
            p = r["payload"]
            if r["type"] != "prediction" or p["phase"] != "target":
                continue
            label = canonical.get(p["branch"])
            if label is None:
                continue
            if p["position"] != 0:
                if label in "AB":
                    cell = later[(r["history"], p["task"], p["position"])]
                    require(label not in cell, "Duplicate post-feedback prediction")
                    cell[label] = (p["observation"], p["decision"]["expertVotes"], p["decision"]["expertPredictions"],
                                   p["decision"]["regulator"], p["prediction"])
                continue
            task = seen[(r["history"], p["task"])]
            require(label not in task and p["before"]["expertVotes"] == [0, 0]
                    and p["before"]["cueVotes"] == [0] * 4 and not p["before"]["pending"],
                    "Duplicate first event or uncleared task memory")
            task[label] = (p["observation"], p["prediction"])
    keys = {(h["id"], i) for h in histories for i in range(4)}
    require(set(seen) == keys, "Incomplete first-target trial coverage")
    eq = sum(set(arms) == set(ARMS) and len(set(arms.values())) == 1 for arms in seen.values())
    zero = sum(all(arms.get(a, (None, -1))[1] == 0 for a in ARMS) for arms in seen.values())
    require(eq == zero == len(keys), "First target predictions differ or carry nonneutral answers")
    require(set(later) == {(h, t, j) for h, t in keys for j in range(1, 8)}, "Incomplete causal contrast")
    changed, changed_histories, by_position = 0, set(), [0]*8
    for (history, task, position), pair in later.items():
        a, b = pair["A"], pair["B"]
        require(a[:3] == b[:3], "A and B saw different cues or acquired different task-local votes")
        if a[4] != b[4]:
            require(a[3] != b[3], "Prediction difference without a regulator difference")
            changed += 1
            changed_histories.add(history)
            by_position[position] += 1
    return {"targets": len(keys), "equalPhysicalCuesAndResponses": eq, "allThreePredictZero": zero,
            "laterPredictionsComparedAB": len(later), "divergentLaterPredictionsAB": changed,
            "divergencesByPosition": by_position, "historiesWithDivergence": len(changed_histories)}


def add_cost(rows):
    total = Counter()
    for row in rows:
        total.update(row)
    return dict(total)


def extract(plan, run, branches, configs):
    rows = []
    with (run / "histories.jsonl").open("rb") as stream:
        for line in stream:
            h = json.loads(line)
            sources = {s["configuration"]: s for s in h["sources"]}
            by_id = {b["id"]: b for b in h["branches"]}
            group = {a: by_id[branches[a]] for a in ARMS}
            exp, ref = (sources[c] for c in configs)
            reg = exp["regulator"]
            require(group["A"]["initialRegulator"] == reg and group["B"]["initialRegulator"] == 0
                    and exp["n"] == ref["n"] == 48, "Insufficient source experience or incorrect intervention")
            for a in ARMS:
                b = group[a]
                require(b["n"] == 32 and len(b["positionErrors"]) == 8 and len(b["taskErrors"]) == 4
                        and sum(b["positionErrors"]) == sum(b["taskErrors"]) == b["errors"],
                        "Incomplete target trajectory")
            target = h["axis"] ^ int(h["mismatch"])
            aligned = lambda axis: reg != 0 and (reg > 0) == (axis == 0)
            rows.append(dict(id=h["id"], axis=h["axis"], mismatch=h["mismatch"], targetAxis=target,
                             regulator=reg, alignsSource=aligned(h["axis"]), alignsTarget=aligned(target),
                             changesInSource=exp["regulatorChanges"], arms=group,
                             sources=dict(adaptive=exp["work"], fixed=ref["work"]), charged=h["work"]))
    require([h["id"] for h in rows] == [h["id"] for h in plan["histories"]], "Incomplete panel")
    return rows


def describe(rows):
    n = len(rows)
    require(n > 0, "Empty summary stratum")
    counts = {a: sum(h["arms"][a]["errors"] for h in rows) for a in ARMS}
    positions = {a: [sum(h["arms"][a]["positionErrors"][j] for h in rows) for j in range(8)] for a in ARMS}
    harms = {}
    for b in "BC":
        difference = [(h["id"], h["arms"][b]["errors"] - h["arms"]["A"]["errors"]) for h in rows]
        harms[b] = dict(improved=sum(v > 0 for _, v in difference), tied=sum(v == 0 for _, v in difference),
                        harmed=[{"id": i, "extraErrors": -v} for i, v in difference if v < 0],
                        relativeReduction=1 - counts["A"] / counts[b] if counts[b] else None)
    return dict(histories=n, targets=n*4, targetEventsPerArm=n*32, errors=counts,
                meanError={k: v/(n*32) for k, v in counts.items()}, byPositionErrors=positions,
                byPositionTrialsPerArm=n*4, byPositionErrorRate={a: [v/(n*4) for v in positions[a]] for a in ARMS},
                sourceRegulator=dict(frequencies=dict(sorted(Counter(h["regulator"] for h in rows).items())),
                                     alignedWithSource=sum(h["alignsSource"] for h in rows),
                                     alignedWithTarget=sum(h["alignsTarget"] for h in rows),
                                     neutral=sum(h["regulator"] == 0 for h in rows),
                                     historiesWithSourceChanges=sum(h["changesInSource"] > 0 for h in rows),
                                     changesDuringExposure=sum(h["changesInSource"] for h in rows)),
                contrastWithExperienced=harms)


def describe_panel(rows):
    result = {}
    for mismatch in sorted({h["mismatch"] for h in rows}):
        subset = [h for h in rows if h["mismatch"] == mismatch]
        result["mismatch" if mismatch else "matched"] = {
            "observedOverall": describe(subset),
            "strata": [{"sourceAxis": a, "targetAxis": a ^ int(mismatch),
                        **describe([h for h in subset if h["axis"] == a])} for a in (0, 1)]}
    return result


def costs(rows):
    source = {kind: add_cost(h["sources"][kind] for h in rows) for kind in ("adaptive", "fixed")}
    targets = {a: add_cost(h["arms"][a]["work"] for h in rows) for a in ARMS}
    inclusive = {a: add_cost([targets[a], source["fixed" if a == "C" else "adaptive"]]) for a in ARMS}
    charged = add_cost(h["charged"] for h in rows)
    require(add_cost([*source.values(), *targets.values()]) == charged,
            "Physical whole-history accounting omitted or duplicated branches")
    return dict(histories=len(rows), sourceTasksPerConfig=4*len(rows), targetTasksPerArm=4*len(rows),
                sourceByConfig=source, targetByBranch=targets, standAloneSourcePlusTargetByBranch=inclusive,
                totalPhysicalWorkSharedAdaptiveSourceOnce=charged,
                instructionsPerNewCueOutcome={a: t["instructions"]/t["observations"] for a, t in targets.items()},
                totalPhysicalPerHistory={k: v/len(rows) for k, v in charged.items()})


def rng():
    s = 0x4a17cab1
    while True:
        s ^= (s << 13) & 0xffffffff
        s ^= s >> 17
        s ^= (s << 5) & 0xffffffff
        yield s


def independent_tests(rows):
    random = rng()
    results = []
    for arm in "BC":
        groups = [[h for h in rows if h["axis"] == axis] for axis in (0, 1)]
        diffs = [[(h["arms"][arm]["errors"]-h["arms"]["A"]["errors"])/32 for h in group] for group in groups]
        means = {a: mean(mean(h["arms"][a]["errors"]/32 for h in group) for group in groups) for a in ("A", arm)}
        exact = {a: sum(Fraction(sum(h["arms"][a]["errors"] for h in g), len(g)*32*2)
                        for g in groups) for a in ("A", arm)}
        rel = 1 - means["A"]/means[arm] if means[arm] else None
        signs = [d for g in diffs for d in g if d != 0]
        k = min(sum(d > 0 for d in signs), sum(d < 0 for d in signs))
        p = min(1, 2*sum(math.comb(len(signs), j) for j in range(k+1))/2**len(signs))
        samples = []
        for _ in range(20000):
            effect = 0
            for g in diffs:
                stop = (2**32 // len(g)) * len(g)
                total = 0
                for _ in g:
                    word = next(random)
                    while word >= stop:
                        word = next(random)
                    total += g[word % len(g)]
                effect += total / len(g) / 2
            samples.append(effect)
        samples.sort()
        def q(frac):
            at = frac * (len(samples) - 1)
            l, r = math.floor(at), math.ceil(at)
            return samples[l] + (at-l)*(samples[r]-samples[l])
        results.append(dict(ref=arm, meanA=means["A"], meanReference=means[arm], relative=rel,
                            difference=mean(mean(g) for g in diffs), ci95=[q(.025), q(.975)], p=p,
                            practicalPass=exact[arm] > 0 and 10*exact["A"] <= 9*exact[arm],
                            degenerate=samples[0] == samples[-1], nonzeroSigns=len(signs), ties=len(rows)-len(signs)))
    running = 0
    for rank, r in enumerate(sorted(results, key=lambda item: item["p"])):
        running = max(running, min(1, (2-rank)*r["p"]))
        r["holm"] = running
        r["pass"] = r["practicalPass"] and r["ci95"][0] > 0 and running <= .05
    return results


def verify_registered(results, registered):
    for independent, official in zip(results, registered["estimates"], strict=True):
        require(all(independent[k] == official[k] for k in ("ref", "degenerate", "practicalPass", "pass")),
                "Registered decision differs")
        for k in ("meanA", "meanReference", "relative", "difference", "p", "holm", "ci95"):
            first, second = independent[k], official[k]
            pairs = zip(first, second, strict=True) if k == "ci95" else [(first, second)]
            for a, b in pairs:
                require(a == b or (a is not None and b is not None and math.isclose(a, b, rel_tol=1e-12, abs_tol=1e-15)),
                        "Registered numerical result differs: " + k)


def worker(report, role, plan_path):
    r = load(report)
    command = r["command"]
    require(r["phase"] == role and r["status"] == "PASS" and r["workerExitCode"] == 0 and
            r["jobProcessesStillActive"] == 0 and r["conservativeSumPeakBytes"] <= r["limitMiB"]*2**20 <= 512*2**20
            and r["experimentCpuAfterNs"] <= r["experimentCpuCapNs"] <= 21600*10**9 and
            r["samples"] > 0 and r["timeoutSeconds"] > 0 and command[-3] == "run",
            "Unqualified scientific process")
    base = Path(r["cwd"])
    # A preserved repository may be relocated for analysis. Validate the executed plan content when its original is available.
    prior = base / command[-2]
    if prior.is_file():
        require(digest(prior) == digest(plan_path), "Resource report belongs to a different plan")
    require(prior.name == plan_path.name, "Different plan name in audited run")
    return {k: r[k] for k in ("id", "phase", "jobCpuNs", "wallSeconds", "chargedCpuNs", "watchdogCpuNs",
                "conservativeSumPeakBytes", "maxGapMs", "workerPid", "workerBirthFiletime", "experimentCpuAfterNs")}


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    for k in ("plan", "run", "dev-plan", "dev-run", "selection", "verified", "primary-resource",
              "replay-resource", "stats", "out"):
        parser.add_argument("--" + k, required=True, type=Path)
    a = parser.parse_args()
    plan, dev, selection = map(load, (a.plan, a.dev_plan, a.selection))
    final_hash, dev_hash = digest(a.plan), digest(a.dev_plan)
    inventory(a.run, plan, final_hash)
    inventory(a.dev_run, dev, dev_hash)
    require(selection["planSha256"] == dev_hash, "Selection evidence belongs to a different development panel")
    final_cfg, dev_cfg = check_plan(plan, dev, selection)
    confirm_seed_commitment(a.plan, plan["histories"])
    verified = load(a.verified)
    require(verified["verified"] and verified["uniqueHistories"] == len(plan["histories"]) and
            verified["replayPayloadsMatched"] == 5 and verified["planSha256"] == final_hash,
            "Missing independent exact replay or VM trace verification")
    primary, replay = worker(a.primary_resource, "main", a.plan), worker(a.replay_resource, "replay", a.plan)
    require(primary["id"] != replay["id"] and (primary["workerPid"], primary["workerBirthFiletime"]) !=
            (replay["workerPid"], replay["workerBirthFiletime"]), "Worker process reused for replay")
    final = extract(plan, a.run, *final_cfg)
    dev_rows = extract(dev, a.dev_run, *dev_cfg)
    first = first_events(a.run, final_cfg[0], plan["histories"])
    result = independent_tests(final)
    registered = load(a.stats)
    require([h["id"] for h in registered["histories"]] == [h["id"] for h in final], "Registered history ID mismatch")
    verify_registered(result, registered)
    costing = costs(final)
    require(verified["scansWork"] == costing["totalPhysicalWorkSharedAdaptiveSourceOnce"] and
            verified["historyReads"] == len(final), "Final verification workload mismatch")
    evidence = dict(finalPlanSha256=final_hash, developmentPlanSha256=dev_hash,
                    exactReplayAndStateReconstruction=digest(a.verified), selection=digest(a.selection),
                    registeredInference=digest(a.stats), primaryResource=digest(a.primary_resource),
                    replayResource=digest(a.replay_resource))
    payload = dict(evidence=evidence, confirmedHistories=len(final), firstTargetOpportunity=first,
                   confirmation=describe_panel(final), selectedDevelopmentArms=describe_panel(dev_rows),
                   confirmationCosts=costing, scientificProcesses=dict(primary=primary, replay=replay),
                   tests=result, bothPracticalAndStatisticalGatesPass=all(r["pass"] for r in result),
                   changesByHistory=[dict(id=h["id"], reg=h["regulator"], axis=h["axis"], sourceChanges=h["changesInSource"],
                                          targetErrors={arm:h["arms"][arm]["errors"] for arm in ARMS}) for h in final])
    with a.out.open("x", encoding="utf-8", newline="\n") as output:
        json.dump(payload, output, indent=2, allow_nan=False)
        output.write("\n")
    print(json.dumps({"histories":len(final), "bothPracticalAndStatisticalGatesPass":payload["bothPracticalAndStatisticalGatesPass"]}))


if __name__ == "__main__":
    main()
