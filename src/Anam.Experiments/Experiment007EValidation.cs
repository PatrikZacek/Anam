using Anam.Engine;
namespace Anam.Experiments;

/// <summary>Read-only evidence validation; cannot supply candidates or edit learner state.</summary>
public static class Experiment007EValidation
{
    /// <summary>Requires exact VM construction, trial isolation and strict atomic publication.</summary>
    public static void Verify(NeuralMachine machine)
    {
        void Check(bool ok,string reason){if(!ok)throw new InvalidOperationException(reason);}
        var ram=new byte[256];var stages=0;var audit=machine.ReadAudit();
        foreach(var entry in audit)
        {
            if(entry.Actor==3&&entry.Operation=="ram-write")ram[int.Parse(entry.Detail,System.Globalization.CultureInfo.InvariantCulture)]=Convert.ToByte(entry.After,16);
            if(entry.Actor==3&&entry.Operation=="stage")
            {Check(entry.Success&&entry.After==Convert.ToHexString(ram.AsSpan(0,132)),"007-E construction provenance failure");stages++;}
        }
        var attempts=machine.ReadCircuitAudit();
        Check(stages==2*attempts.Count,"Two stages per candidate");
        Check(audit.Where(e=>e.Origin=="Core").All(e=>e.Tick==0),"Post-freeze Core intervention");
        Check(attempts.All(a=>a.Programs is {Length:2}&&a.Programs[0].Target==1&&a.Programs[1].Target==4),"Joint pair identity");
        Check(attempts.All(a=>a.LiveBeforeTrialSha256==a.LiveAfterTrialSha256),"Trial isolation");
        var slots=audit.Where(e=>e.Operation=="circuit-stage-v2"&&e.Success).ToArray();
        for(var i=0;i<attempts.Count;i++)
            Check(attempts[i].Programs![0].CodeHex==slots[2*i].After&&attempts[i].Programs![1].CodeHex==slots[2*i+1].After,"Staging provenance");
        byte score=0;
        foreach(var attempt in attempts.Where(a=>a.Committed))
        {Check(attempt.ExecutionValid&&attempt.ExposedScore>score,"Strict improvement");score=attempt.ExposedScore;}
        Check(score==machine.ReadMemory(3)[137],"Installed score");
        Check(machine.GetStatistics().ProgramWrites==2*attempts.Count(a=>a.Committed),"Atomic publication");
        Check(machine.CapturePublicationSnapshot().Authors.Length==0,"Stale stage");
    }
}
