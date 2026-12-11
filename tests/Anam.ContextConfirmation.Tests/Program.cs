using System.Text.Json;
using Anam.Experiments;
if(args.Length!=1||Directory.Exists(args[0]))throw new ArgumentException("New output");Directory.CreateDirectory(args[0]);
using var trace=new Experiment008C1BTrace(Path.Combine(args[0],"traces.jsonl.gz"));
var checks=new List<object>();
void Check(bool value,string name){checks.Add(new{name,pass=value});if(!value)throw new Exception(name);}
var f=new Experiment008C2Fsm();
f.Advance(40,[new(1,6,1),new(4,0,3),new(8,2,1)]);
var retained=f.Clone(true);var checkpoint=f.Clone();
var p=retained.Advance(56,[new(41,6,1),new(44,0,3)]);Check(p.Outputs.SequenceEqual([46L]),"FSM positive before outcome");
var none=f.Clone(true);Check(none.Advance(56,[new(44,0,3)]).Outputs.Length==0,"FSM missing context");
var expired=f.Clone(true);Check(expired.Advance(76,[new(41,6,1),new(60,0,3)]).Outputs.Length==0,"FSM expired context");
f.Advance(80,[new(41,6,2),new(44,0,3),new(48,2,1)]);checkpoint.Advance(80,[new(41,6,2),new(44,0,3),new(48,2,1)]);
Check(JsonSerializer.Serialize(f.Snapshot())==JsonSerializer.Serialize(checkpoint.Snapshot()),"FSM exact snapshot continuation");
f.Advance(120,[new(81,6,2),new(84,0,3)]);
var a=f.Clone(true);var b=f.Clone(true);Check(a.Advance(136,[new(121,6,1),new(124,0,3)]).Outputs.Length==1&&b.Advance(136,[new(121,6,2),new(124,0,3)]).Outputs.Length==0,"FSM selective update preserves other association");
var reset=f.Clone(true);reset.Intervene("config",0);Check(reset.Advance(136,[new(121,6,1),new(124,0,3)]).Outputs.Length==0,"FSM persistent reset");
trace.Write(new{kind="FSM-fixtures",checks,state=f.Snapshot()});
int comparisons=0;var mismatches=new List<object>();
foreach(string condition in new[]{"SC","DATA","FSM"})foreach(int phase in Enumerable.Range(0,4))foreach(int gap in new[]{3,7,11,19})
{
    var s=new Experiment008C2Subject(condition);s.Advance(40,[new(1,6,1),new(4,0,3),new(8,2,1)]);
    var shortClone=s.Clone();var fullClone=s.Clone();long ct=41+phase,qt=ct+gap;
    Experiment008C2Event[] inputs=[new(ct,6,1),new(qt,0,3)];
    var shortRun=shortClone.Advance(Experiment008C1BDiagnostics.End(ct,qt),inputs);var fullRun=fullClone.Advance(80+phase,inputs);
    Check(shortRun.Outputs.SequenceEqual(fullRun.Outputs),"short/full output "+condition+"/"+phase+"/"+gap);
    trace.Write(new{condition,phase,gap,shortRun,fullRun});comparisons++;
}
// Cross-model equality is descriptive, not an acceptance requirement.
foreach(int phase in Enumerable.Range(0,4))foreach(int gap in new[]{3,7,11})
{
    var vm=new Experiment008C2Subject("SC");var model=new Experiment008C2Subject("FSM");
    Experiment008C2Event[] inputs=[new(1+phase,6,1),new(1+phase+gap,0,3),new(5+phase+gap,2,1)];vm.Advance(40,inputs);model.Advance(40,inputs);
    var vr=vm.Clone().Advance(56,[new(41,6,1),new(44,0,3)]);var mr=model.Clone().Advance(56,[new(41,6,1),new(44,0,3)]);
    if(!vr.Outputs.SequenceEqual(mr.Outputs))mismatches.Add(new{phase,gap,VM=vr.Outputs,FSM=mr.Outputs});
}
File.WriteAllText(Path.Combine(args[0],"results.json"),JsonSerializer.Serialize(new{status="PASS",checks,windowPairs=comparisons,descriptiveVmFsmMismatches=mismatches}));
return 0;
