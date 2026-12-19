// Replaceable adapter between the page and the learner.
// The live adapter calls the real, frozen Anam learner compiled to WebAssembly.
// Every method returns a plain object: { ok: true, ... } or { ok: false, code, message }.

export async function startLiveEngine() {
  const { dotnet } = await import('./_framework/dotnet.js?v=dev');
  const runtime = await dotnet.withDiagnosticTracing(false).create();
  const config = runtime.getConfig();
  const exports = await runtime.getAssemblyExports(config.mainAssemblyName);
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
