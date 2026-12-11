# Reproducing ANAM-L2L-01

Use Windows, .NET SDK 10.0.302 / Microsoft.NETCore.App 10.0.10, Node.js and Python 3.12 or newer with Windows job-object support. Only the .NET platform libraries are required. Start in the published research directory. The original checkout supplies the historical engine and preserved evidence. The standalone project also includes its exact engine dependency, including files that were untracked before the research branch.

For a complete published directory, run the following command with a new destination. It verifies the source and executable bundles, runs one independent worker on the frozen inputs, compares every deterministic artifact to the published primary, reconstructs the schedule and machine audit, and recomputes both paired tests. It opens a separate reproduction ledger.

```powershell
python -B research/reproduce.py ../replay-l2l-new
```

On the original machine use the Python executable under the Codex primary runtime's dependencies/python directory when Python has no PATH alias. If working from a Git checkout, ignored bin files can be restored from the binary bundle. The following example restores into a fresh directory, copies the freeze archives and manifest into it, and uses the published raw primary for comparison.

```powershell
$published = (Get-Location).Path
python -B research/restore.py . ../restored-l2l-new
if ($LASTEXITCODE) { throw 'Failed to restore' }
Copy-Item -LiteralPath freeze -Destination ../restored-l2l-new/freeze -Recurse
python -B ../restored-l2l-new/research/reproduce.py ../replay-restored-new "$published/runs/confirmation-main"
```

To rebuild from source, use a separate restored directory. The normal build is `dotnet build src/Anam.L2L/Anam.L2L.csproj -c Release --configfile NuGet.Config --disable-build-servers '-m:1' '-p:UseSharedCompilation=false' '-nodeReuse:false'`. Invoke it through tools/meter.py with phase build, a fresh report, a fresh reproduction ledger and a 180-second timeout. Exact-binary verification uses the archived DLLs because build environment and path can affect compiler output. The mechanics command is `dotnet src/Anam.L2L/bin/Release/net10.0/Anam.L2L.dll mechanics NEW.json`. The panel entry point is the same DLL followed by `run PLAN.json EMPTY_DIRECTORY`. Meter each of these through the corresponding phase. plans/round1.json and plans/selected-engineering.json reproduce the development and selected-configuration fixtures.

The frozen statistics program accepts a plan, histories.jsonl and a new JSON output path. research/verify_run.py reads live traces, independently rebuilds the schedules and transition rules, checks the incremental VM audit and verifies complete replay payload hashes. research/acceptance.py independently checks the inferential decisions and reports target-only, whole-history and shared-source costs. Its recorded invocation in the acceptance resource sidecar lists every input. See tools/resource-monitor.md for ledger verification and the process identity and budget fixtures.
