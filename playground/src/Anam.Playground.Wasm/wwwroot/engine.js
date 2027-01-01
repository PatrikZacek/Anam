// Replaceable adapter between the pages and the C# side, compiled to WebAssembly.
// One runtime serves every page: Adam (PlaygroundExports), the Circuit Designer (CircuitExports),
// Rerun the Study (StudyExports), Pip's Cookie Orders (CookieExports), Teach Anam to Draw (DrawingExports) and
// Motion Lab (MotionExports).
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

export async function startCookieEngine() {
  const exports = await loadExports();
  const api = exports.CookieExports;
  const call = (fn, ...args) => JSON.parse(api[fn](...args));
  const state = call('State');
  if (!state.ok) throw new Error(state.message);
  return {
    state,
    view: () => call('State'),
    newLesson: addToken => call('NewLesson', addToken),
    give: (verb, quantity, tray) => call('Give', verb, quantity, tray),
    verdict: (order, attempt, right) => call('Verdict', order, attempt, right),
    setAside: () => call('SetAside'),
    startService: () => call('StartService'),
    serveNext: () => call('ServeNext'),
    endService: () => call('EndService'),
    newDay: () => call('NewDay'),
    saveBook: () => call('SaveBook'),
    openBook: json => call('OpenBook', json),
    inspect: activation => call('Inspect', activation),
    listing: hex => call('Listing', hex),
    experiment: name => call('Experiment', name),
  };
}

export async function startDrawingEngine() {
  const exports = await loadExports();
  const api = exports.DrawingExports;
  const call = (fn, ...args) => JSON.parse(api[fn](...args));
  const state = call('State');
  if (!state.ok) throw new Error(state.message);
  return {
    state,
    view: () => call('State'),
    fresh: (side, sight) => call('Fresh', side, sight),
    show: (picture, name) => call('Show', picture, name),
    verdict: (attempt, right) => call('Verdict', attempt, right),
    follow: (run, round, a, b) => call('Follow', run, round, a, b),
    inspect: (run, round, cell) => call('Inspect', run, round, cell),
    compare: mode => call('Compare', mode),
    scale: (picture, side) => call('Scale', picture, side),
    benchStart: (side, device) => call('BenchStart', side, device),
    benchEpisode: (seed, warmup) => call('BenchEpisode', seed, warmup),
    benchRedraws: (count, warmup) => call('BenchRedraws', count, warmup),
    benchReport: () => call('BenchReport'),
    benchCancel: () => call('BenchCancel'),
  };
}

export async function startMotionEngine() {
  const exports = await loadExports();
  const api = exports.MotionExports;
  const call = (fn, ...args) => JSON.parse(api[fn](...args));
  return {
    sixOpen: (id, file) => call('SixOpen', id, file),
    sixProbe: (stage, move, bypass) => call('SixProbe', stage, move, bypass),
    sixTrainStart: () => call('SixTrainStart'),
    sixTrain: milliseconds => call('SixTrain', milliseconds),
    sixTrainStop: () => call('SixTrainStop'),
    signsOpen: (id, file) => call('SignsOpen', id, file),
    signsAsk: (cue, switched, practiced) => call('SignsAsk', cue, switched, practiced),
    signsDirect: (plan, practiced) => call('SignsDirect', plan, practiced),
    signsPracticeStart: () => call('SignsPracticeStart'),
    signsPractice: milliseconds => call('SignsPractice', milliseconds),
    signsPracticeStop: () => call('SignsPracticeStop'),
    feedbackOpen: (id, file) => call('FeedbackOpen', id, file),
    feedbackStart: () => call('FeedbackStart'),
    feedbackReport: success => call('FeedbackReport', success),
    feedbackNext: (cue, switched) => call('FeedbackNext', cue, switched),
    jointsOpen: () => call('JointsOpen'),
    jointsJudge: () => call('JointsJudge'),
    jointsReport: good => call('JointsReport', good),
    jointsNext: target => call('JointsNext', target),
    jointsPracticeStart: (start, other) => call('JointsPracticeStart', start, other),
    jointsPractice: milliseconds => call('JointsPractice', milliseconds),
    jointsPracticeStop: () => call('JointsPracticeStop'),
  };
}
