// Replaceable adapter between the pages and the C# side, compiled to WebAssembly.
// One runtime serves every page: Adam (PlaygroundExports), the Circuit Designer (CircuitExports) and
// Rerun the Study (StudyExports).
// Every method returns a plain object: { ok: true, ... } or { ok: false, code, message }.
// The runtime URL resolves from this module's own location, so pages in subfolders share /_framework/.

let runtime = null;

async function loadExports() {
  runtime ??= (async () => {
    const { dotnet } = await import(new URL('./_framework/dotnet.js?v=dev', import.meta.url).href);
    const rt = await dotnet.withDiagnosticTracing(false).create();
    return rt.getAssemblyExports(rt.getConfig().mainAssemblyName);
  })();
  return runtime;
}

export async function startLiveEngine() {
  const exports = await loadExports();
  const api = exports.PlaygroundExports;
  const call = (fn, ...args) => JSON.parse(api[fn](...args));

  const probe = call('Runtime');
  if (!probe.ok) throw new Error(probe.message);

  return {
    kind: 'live',
    dotnet: probe.dotnet,
    predict: cue => call('Predict', cue),
    observe: action => call('Observe', action),
    newRule: () => call('NewRule'),
    startOver: () => call('StartOver'),
    split: () => call('Split'),
    rewind: () => call('Rewind'),
    rejoin: () => call('Rejoin'),
    predictBoth: cue => call('PredictBoth', cue),
    observeBoth: action => call('ObserveBoth', action),
    trace: (who, kind) => call('Trace', who, kind),
    program: () => call('Program'),
  };
}

export async function startCircuitEngine() {
  const exports = await loadExports();
  const api = exports.CircuitExports;
  const call = (fn, ...args) => JSON.parse(api[fn](...args));
  const examples = call('Examples');
  if (!examples.ok) throw new Error(examples.message);
  return {
    examples,
    apply: (design, fresh) => call('Apply', JSON.stringify(design), fresh),
    reset: () => call('Reset'),
    send: value => call('Send', value),
    step: () => call('Step'),
    setInput: nodeId => call('SetInput', nodeId),
    present: design => call('Present', JSON.stringify(design)),
    readDocument: text => call('ReadDocument', text),
    exportDesign: design => call('Export', JSON.stringify(design)),
    snapshot: () => call('Snapshot'),
    trace: activationId => call('Trace', activationId),
    memory: nodeId => call('Memory', nodeId),
  };
}

export async function startStudyEngine() {
  const exports = await loadExports();
  const api = exports.StudyExports;
  const call = (fn, ...args) => JSON.parse(api[fn](...args));
  const programs = call('Programs');
  if (!programs.ok) throw new Error(programs.message);
  return {
    programs,
    loadConfirmation: (plan, histories) => call('LoadConfirmation', plan, histories),
    loadDevelopment: (plan, histories) => call('LoadDevelopment', plan, histories),
    step: panel => call('Step', panel),
    progress: panel => call('Progress', panel),
    resetPanel: panel => call('ResetPanel', panel),
    detail: (panel, position) => call('Detail', panel, position),
    fresh: (seed, axis, mismatch) => call('Fresh', seed, axis, mismatch),
    trace: (run, task, position) => call('Trace', run, task, position),
  };
}
