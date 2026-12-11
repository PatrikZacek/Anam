'use strict';
const fs = require('fs'), path = require('path'), zlib = require('zlib'), crypto = require('crypto');
const { pipeline } = require('stream/promises');
const { once } = require('events');
const { summarize, hash } = require('./resources008c.cjs');
const evidence = 'results/experiment-008-c1';
const read = p => JSON.parse(fs.readFileSync(p));
const write = (p, value) => fs.writeFileSync(p, JSON.stringify(value, null, 2), { flag: 'wx' });
const artifact = p => ({ path: p, bytes: fs.statSync(p).size, sha256: hash(p) });
async function inflatedHash(file) {
  const h = crypto.createHash('sha256');
  for await (const chunk of fs.createReadStream(file).pipe(zlib.createGunzip())) h.update(chunk);
  return h.digest('hex');
}
async function main() {
  const preservation = [];
  for (const [inventory, field] of [['docs/Experiment-008-B-freeze.json', 'sources'], ['docs/Experiment-008-B-historical-preimages.json', null], ['docs/Experiment-008-B-manifest.json', 'artifacts']]) {
    const doc = read(inventory), entries = field ? doc[field] : doc;
    for (const item of entries) {
      const actual = hash(item.path), pass = actual.toLowerCase() === item.sha256.toLowerCase();
      preservation.push({ inventory, path: item.path, expected: item.sha256, actual, pass });
      if (!pass) throw Error('Historical mismatch ' + item.path);
    }
  }
  const oldTrace = await inflatedHash(evidence + '/008a-regression/traces.json.gz');
  if (oldTrace !== '30b0be1abbde9f5206cd6d4d2d6fa5b15f75fc5c128a18c0dc49ccbe8528fe1b') throw Error('008-A trace mismatch');
  const replay = ['results.json', 'traces.jsonl.gz'].map(name => ({ name, primary: hash(evidence + '/mechanics-final/' + name), replay: hash(evidence + '/mechanics-replay/' + name) }));
  const gateReplay = ['results.json', 'progress.jsonl'].map(name => ({ name, primary: hash(evidence + '/gate/' + name), replay: hash(evidence + '/gate-replay/' + name) }));
  if ([...replay, ...gateReplay].some(x => x.primary !== x.replay)) throw Error('Independent engineering replay mismatch');
  const sidecars = fs.readdirSync(evidence).filter(n => n.endsWith('.resources.json')).sort().map(n => ({ ...artifact(evidence + '/' + n), measurement: read(evidence + '/' + n) }));
  const runtime = sidecars.filter(x => !path.basename(x.path).startsWith('build'));
  if (sidecars.some(x => x.measurement.status !== 'PASS' || x.measurement.samples <= 0)) throw Error('Monitor failure');
  if (sidecars.some(x => x.measurement.exitCode !== 0 && !/\/gate(-replay)?\.resources\.json$/.test(x.path))) throw Error('Unexpected test failure');
  const gate = read(evidence + '/gate/results.json');
  if (gate.status !== 'C1_RESOURCE_FEASIBILITY_FAIL') throw Error('This exporter is only for the recorded failed gate');
  const interpretations = {
    LOCAL_CONTEXT_ACQUISITION: 'DEMONSTRATED_IN_ENGINEERING_FIXTURES_ONLY',
    SIMULTANEOUS_ASSOCIATION_RETENTION: 'THREE_LOCAL_PARAMETERS_COEXIST_IN_FIXTURE; SCIENTIFIC_CROSSED_TASK_NOT_EVALUATED',
    SELECTIVE_CONTEXTUAL_REVERSAL: 'ONE_PARAMETER_REVERSED_WITH_OTHERS_PRESERVED_IN_FIXTURE_ONLY',
    TEMPORAL_ASSOCIATION_DEPENDENCE: 'MISSING_AND_LATE_OUTCOME_CONTROLS_PASS; REGISTERED_CONTRAST_NOT_EVALUATED',
    CODE_MODIFICATION_CAUSALITY: 'FIXTURE_CODE_RESET_REMOVES_SC_SSC_RESPONSE; DATA_RESET_REMOVES_DATA_RESPONSE',
    SYNAPTIC_PLASTICITY_ADDITIONAL_BENEFIT: 'NOT_ESTABLISHED',
    CODE_VS_DATA_ADVANTAGE: 'NOT_ESTABLISHED',
    MULTI_NEURON_CAUSAL_NECESSITY: 'PATHS_AND_OWNERS_CAUSAL_IN_THIS_TOPOLOGY; MULTIPLE_NEURONS_NOT_SHOWN_NECESSARY',
    CONVENTIONAL_FSM_EQUIVALENCE: 'NOT_EVALUATED_FOR_008C; AUTHORED_RULE_IS_FINITE_STATE',
    WITHIN_FAMILY_ROBUSTNESS: 'LIMITED_ENGINEERING_DELAY_AND_ORDER_CHECKS_ONLY',
    RESOURCE_COMPLIANCE: 'FAIL_WHOLE_CASE_AUDIT_BUDGET; MEASURED_PROCESS_SUM_AND_BUILD_GUARDS_PASS',
    EXACT_REPLAY: 'C1_MECHANICS_AND_FAILED_GATE_EXACT; C2_NOT_RUN',
    AUTONOMOUS_RULE_DISCOVERY: 'NOT_DEMONSTRATED_DEVELOPER_AUTHORED_RULE',
    META_LEARNING: 'NOT_DEMONSTRATED',
    AUTONOMOUS_TOPOLOGY_DISCOVERY: 'NOT_DEMONSTRATED_FIXED_TOPOLOGY'
  };
  write('docs/Experiment-008-C1-preservation.json', { preservation, historical008ATrace: oldTrace, replay, gateReplay });
  write('docs/Experiment-008-C1-resources.json', { sidecars, maxRuntimeSampledBytes: Math.max(...runtime.map(x => x.measurement.sumPeakSampledBytes)),
    maxRuntimeConservativeBytes: Math.max(...runtime.map(x => x.measurement.conservativeSumWithWatchdogLifetimePeakBytes)),
    builds: summarize(evidence), historical008BBuildCorrection: summarize('results/experiment-008-b-validation'),
    processCpu: 'NOT_MEASURED by inherited watchdog; wall seconds are not CPU seconds',
    scope: 'One worker and invoking PowerShell watchdog; no separate scientific orchestrator or concurrent helpers. Builds count descendants separately. Finalization has its own external sidecar.' });
  write('docs/Experiment-008-C1-results.json', { version: '008C-C1-v1', status: 'C1_FAIL', decision: 'C2_NOT_RUN',
    blocker: 'RESOURCE_EXHAUSTION: whole-case audit ledger exceeds 100000 at first final endpoint probe. Other endpoints and causal/robustness diagnostics are not yet charged.',
    mechanics: read(evidence + '/mechanics-final/results.json'), feasibility: gate, interpretations,
    historical008A: { status: read(evidence + '/008a-regression/results.json').status, traceSha256: oldTrace },
    historical008B: 'ENGINEERING_PREFLIGHT_PASS_NO_SCIENTIFIC_MATRIX_RERUN', replay, gateReplay,
    regressions: sidecars.filter(x => path.basename(x.path).startsWith('history-')).map(x => ({ path: x.path, exitCode: x.measurement.exitCode })),
    preservationRecords: preservation.length, sourceMutation: 'Existing tracked source and artifacts unchanged; new opt-in files only. No commit or C2 freeze.' });
  fs.copyFileSync(evidence + '/mechanics-final/traces.jsonl.gz', 'docs/Experiment-008-C1-traces.jsonl.gz', fs.constants.COPYFILE_EXCL);
  const paths = new Set(read('docs/Experiment-008-B-freeze.json').sources.map(x => x.path));
  for (const directory of ['src', 'tests', 'scripts']) {
    function scan(dir) { for (const entry of fs.readdirSync(dir, { withFileTypes: true })) {
      if (entry.name === 'bin' || entry.name === 'obj') continue;
      const p = dir + '/' + entry.name;
      if (entry.isDirectory()) scan(p); else if (/\.(cs|csproj|cjs|ps1)$/.test(p)) paths.add(p);
    } } scan(directory);
  }
  for (const p of ['Anam.sln', 'NuGet.Config']) paths.add(p);
  const source = [...paths].sort().map(artifact);
  const gz = zlib.createGzip(), output = fs.createWriteStream('docs/Experiment-008-C1-source.jsonl.gz', { flags: 'wx' });
  const done = pipeline(gz, output);
  for (const item of source) {
    if (item.bytes > 8 * 1024 * 1024) throw Error('Unexpected oversized source entry');
    if (!gz.write(JSON.stringify({ ...item, contentBase64: fs.readFileSync(item.path).toString('base64') }) + '\n')) await once(gz, 'drain');
  }
  gz.end(); await done;
  write('docs/Experiment-008-C1-source-manifest.json', { version: '008C-C1-v1', source, bundle: artifact('docs/Experiment-008-C1-source.jsonl.gz'),
    binaries: fs.readdirSync('tests/Anam.ContextLearning.Tests/bin/Debug/net10.0').filter(n => /\.(dll|pdb|json)$/.test(n)).map(n => artifact('tests/Anam.ContextLearning.Tests/bin/Debug/net10.0/' + n)) });
  console.log(JSON.stringify({ status: 'C1_FAIL', decision: 'C2_NOT_RUN', preservationRecords: preservation.length, runtimePeak: Math.max(...runtime.map(x => x.measurement.sumPeakSampledBytes)), sourceFiles: source.length }));
}
main().catch(e => { console.error(e); process.exitCode = 1; });
