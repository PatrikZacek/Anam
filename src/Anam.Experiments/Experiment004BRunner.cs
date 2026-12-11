using System.Diagnostics;
using Anam.Core;
using Anam.Engine;
namespace Anam.Experiments;

/// <summary>Phase-separated, paired controls with generated-after-freeze sealed tasks.</summary>
public sealed class Experiment004BRunner
{
    /// <summary>Runs one teacher interaction followed by bounded CPU-only evaluation; failures remain results.</summary>
    public async Task<Experiment004BReport> RunAsync(int seed=4004, CancellationToken cancellationToken=default, TeacherLesson? replayLesson=null)
    {
        if(seed<=0) throw new ArgumentOutOfRangeException(nameof(seed));
        using var process=Process.GetCurrentProcess(); var cpu=process.TotalProcessorTime;
        var teacher=new CodexTeacher(); TeacherLesson? lesson=null; DateTimeOffset? generated=null;
        var results=new List<Experiment004TaskResult>();
        try
        {
            lesson=replayLesson == null ? await teacher.TeachAsync(cancellationToken) : TeacherLessonValidator.Parse(System.Text.Json.JsonSerializer.Serialize(replayLesson));
            teacher.Freeze();
            if(!teacher.IsFrozen) throw new InvalidOperationException("Teacher must be frozen before evaluation.");
            using var runBudget=CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            runBudget.CancelAfter(TimeSpan.FromSeconds(20));
            // Curriculum A: teacher-authored k=0 demonstrations. B: related public k=1, reward guidance only.
            foreach(var demo in lesson.Demonstrations)
            {
                var vm=Create(demo,false,false);
                results.Add(Evaluate(vm,"A","full",demo.Family,0,0,false,true,runBudget.Token));
                results.Add(Evaluate(vm,"B","full",demo.Family,0,1,true,true,runBudget.Token));
            }
            // No tasks or task seeds are sent to the teacher; its child process has already exited.
            generated=DateTimeOffset.UtcNow;
            var random=new Random(seed);
            var tasks=new Dictionary<string,int[]>();
            foreach(var demo in lesson.Demonstrations)
                tasks[demo.Family]=Enumerable.Range(2,6).OrderBy(_=>random.Next()).Take(3).ToArray();
            foreach(var condition in new[]{"frozen-programs","no-feedback","no-teacher","teacher-only","full"})
            foreach(var demo in lesson.Demonstrations)
            {
                var warm=Create(demo,condition is "frozen-programs" or "teacher-only",condition=="no-teacher");
                for(var index=0;index<tasks[demo.Family].Length;index++)
                {
                    var target=tasks[demo.Family][index];
                    var cold=Create(demo,condition is "frozen-programs" or "teacher-only",condition=="no-teacher");
                    var feedback=condition is not ("no-feedback" or "teacher-only");
                    results.Add(Evaluate(cold,"C",condition,demo.Family,index,target,false,feedback,runBudget.Token));
                    results.Add(Evaluate(warm,"D",condition,demo.Family,index,target,index>0,feedback,runBudget.Token));
                }
            }
            return Report("completed",null);
        }
        catch(Exception ex) when(ex is not OutOfMemoryException)
        {
            teacher.Freeze(); return Report(ex is OperationCanceledException?"cancelled":"blocked",ex.Message);
        }
        Experiment004BReport Report(string status,string? blocker)
        {
            process.Refresh();
            return new("004B",status,blocker,seed,teacher.IsFrozen,generated,
                "Teacher authors the learning routines; all post-freeze changes execute as VM instructions. Parameter search and warm starts are not meta-learning. " +
                "A uses code demonstrations, B uses reward guidance with zero further teacher hints, C uses fresh sealed tasks, D compares retained state with fresh state. " +
                "Two independent family-specific learners: transfer of learning strategies across families is NOT established. Natural-language explanations are logged, not interpreted by neurons.",
                replayLesson==null?"Live Codex / ChatGPT subscription":"Offline replay of supplied lesson; zero teacher calls",lesson,teacher.Interactions,results,(process.TotalProcessorTime-cpu).TotalMilliseconds,process.PeakWorkingSet64);
        }
    }

    private static NeuralMachine Create(TeacherDemonstration demo,bool frozen,bool blank)
    {
        var vm=new NeuralMachine(Experiment004Limits.Options(frozen));
        if(!blank) vm.Core.InstallProgram(0,new BytecodeAssembler().Assemble(demo.Assembly),true,"Teacher demonstration: "+demo.Family);
        vm.Core.Freeze(); return vm;
    }

    private static Experiment004TaskResult Evaluate(NeuralMachine vm,string phase,string condition,string family,int index,
        int target,bool retained,bool feedback,CancellationToken token)
    {
        using var process=Process.GetCurrentProcess(); var cpu=process.TotalProcessorTime;
        var initial=vm.CaptureSnapshot(); var before=vm.GetStatistics(); var auditStart=vm.ReadAudit().Count;
        var episodes=new List<Experiment004Episode>(); var converged=false;
        // Same public training domain for all conditions; held-out inputs are disjoint.
        byte[] inputs=Enumerable.Range(0,16).Select(i=>(byte)i).ToArray();
        for(var episode=1;episode<=16;episode++)
        {
            token.ThrowIfCancellationRequested(); process.Refresh();
            if(process.WorkingSet64>536870912 || (process.TotalProcessorTime-cpu).TotalSeconds>5)
                throw new InvalidOperationException("VM task CPU/memory budget exceeded.");
            var outputs=inputs.Select(Input).ToArray();
            var correct=outputs.Select((o,i)=>o==Expected(inputs[i])).All(v=>v) && vm.GetStatistics().Faults==before.Faults;
            if(feedback) {vm.Environment.DeliverFeedback(0,correct); vm.RunUntil(vm.CurrentTick+2,token);}
            episodes.Add(new(episode,inputs,outputs,correct,feedback));
            if(correct) {converged=true;break;}
        }
        var preHoldout=Programs();
        var holdoutInputs=Enumerable.Range(32,8).Select(i=>(byte)i).ToArray();
        var holdoutOutputs=holdoutInputs.Select(Input).ToArray();
        var holdout=holdoutOutputs.Select((o,i)=>o==Expected(holdoutInputs[i])).Count(v=>v);
        var final=Programs(); var changed=!preHoldout.SequenceEqual(final);
        var after=vm.GetStatistics(); var trace=vm.ReadAudit().Skip(auditStart).ToArray();
        process.Refresh();
        return new(phase,condition,family,index,target,retained,converged,episodes.Count,holdout,8,changed,
            after.ExecutedInstructions-before.ExecutedInstructions,after.Faults-before.Faults,vm.ActivatedNeurons,after.ProgrammedNeurons,
            trace.Count(e=>e.Operation=="link-create"&&e.Success),trace.Count(e=>e.Operation=="link-remove"&&e.Success),
            trace.Count(e=>e.Origin=="Neuron"&&e.Success&&e.Before!=e.After&&e.Operation is "commit" or "restore" or "poke"),
            trace.Count(e=>e.Operation is "trial" or "commit"&&e.Success),trace.Count(e=>e.Operation is "trial" or "commit"&&!e.Success),
            retained&&converged&&episodes.Count==1&&holdout==8&&!changed,
            (process.TotalProcessorTime-cpu).TotalMilliseconds,process.WorkingSet64,initial,vm.CaptureSnapshot(),holdoutInputs,holdoutOutputs,episodes,trace);

        byte Expected(byte x)=>family=="arithmetic"?unchecked((byte)(x+target)):(byte)(x>target?1:0);
        byte Input(byte value) {token.ThrowIfCancellationRequested();vm.Environment.Stimulate(0,value);vm.RunUntil(vm.CurrentTick+2,token);return vm.ReadMemory(0)[0];}
        string[] Programs()=>Enumerable.Range(0,vm.Options.NeuronCount).Select(i=>Convert.ToHexString(vm.ReadProgram(i))).ToArray();
    }
}
