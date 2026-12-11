using Anam.Tests;

if (args.Length > 0 && args[0] == "007e-engineering") return Experiment007ETests.RunAll();
if (args.Length > 0 && args[0] == "007e-batch") return Anam.Experiments.Experiment007EBatch.Run(int.Parse(args[1]),args[2],args.Length>3);
if (args.Length > 0 && args[0] == "007e-controls") return Anam.Experiments.Experiment007EBatch.Controls(args[1]);
if (args.Length > 0 && args[0] == "007e-sealed") return Anam.Experiments.Experiment007EBatch.Execute(int.Parse(args[1]),args[2],args[3].Split(';').Select(s=>s.Split(',')).Select(v=>(byte.Parse(v[0]),byte.Parse(v[1]))).ToArray());
if (args.Length > 0 && args[0] == "007e-representation") { System.IO.File.WriteAllText(args[1],System.Text.Json.JsonSerializer.Serialize(new Anam.Experiments.Experiment007EProgramSpace().Run())); return 0; }

if (args.Length > 0 && args[0] == "007d") return Experiment007DTests.RunAll(args.Length > 1 ? args[1] : null);

if (args.Length > 0 && args[0] == "007c") return Experiment007CTests.RunAll(args.Length > 1 ? args[1] : null);

if (args.Length > 0 && args[0] == "007b") return Experiment007BTests.RunAll(args.Length > 1 ? args[1] : null);

if (args.Length > 0 && args[0] == "007-feasibility") return Experiment007FeasibilityTests.RunAll(args.Length > 1 ? args[1] : null);

var initial = AnamTests.RunAll();
if (initial != 0) return initial;
var core = await CoreTests.RunAllAsync();
if (core != 0) return core;
var experiment3a = Experiment003Tests.RunAll();
if (experiment3a != 0) return experiment3a;
var experiment3b = await Experiment003BTests.RunAllAsync();
if (experiment3b != 0) return experiment3b;
var experiment4a = Experiment004Tests.RunAll();
if (experiment4a != 0) return experiment4a;
var experiment4b = await Experiment004TeacherTests.RunAllAsync();
if (experiment4b != 0) return experiment4b;
var experiment5 = Experiment005Tests.RunAll();
if (experiment5 != 0) return experiment5;
var experiment6a = Experiment006Tests.RunAll();
if (experiment6a != 0) return experiment6a;
var experiment6b = Experiment006CircuitTests.RunAll();
if (experiment6b != 0) return experiment6b;
var experiment6c = Experiment006SynthesisTests.RunAll();
if (experiment6c != 0) return experiment6c;
var experiment6d = Experiment006DTests.RunAll();
if (experiment6d != 0) return experiment6d;
var experiment6e = Experiment006ETests.RunAll();
if (experiment6e != 0) return experiment6e;
var experiment6f = Experiment006FTests.RunAll();
if (experiment6f != 0) return experiment6f;
var experiment7 = Experiment007FeasibilityTests.RunAll();
if (experiment7 != 0) return experiment7;
var experiment7b = Experiment007BTests.RunAll();
if (experiment7b != 0) return experiment7b;
var experiment7c = Experiment007CTests.RunAll();
return experiment7c != 0 ? experiment7c : Experiment007DTests.RunAll();

