using System.IO.Compression;
using System.Text.Json;
using Anam.Experiments;
namespace Anam.Cli;
/// <summary>CPU-only engineering demonstration. No command in this entry point launches 008-B.</summary>
public static class Experiment008ACommand
{
    /// <summary>Exports exact initial byte maps and deterministic paired/unpaired/reversal observations to a new directory.</summary>
    public static int Run(string output)
    {
        if (Directory.Exists(output)) throw new IOException("Refusing existing output directory.");
        Directory.CreateDirectory(output);
        using(var spec = new FileStream(Path.Combine(output,"byte-maps.json"),FileMode.CreateNew))
            JsonSerializer.Serialize(spec,new {Contract="local-plasticity-v1",Sequence=Convert.ToHexString(Experiment008APrograms.Sequence(2,5)),Homeostasis=Convert.ToHexString(Experiment008APrograms.Homeostasis()),Structural=Convert.ToHexString(Experiment008APrograms.Structural()),DataReference=Convert.ToHexString(Experiment008APrograms.Sequence(2,5,true)),Relay=Convert.ToHexString(Experiment008APrograms.Relay()),Readout=Convert.ToHexString(Experiment008APrograms.Readout())});
        using var file = new FileStream(Path.Combine(output,"traces.json.gz"),FileMode.CreateNew);
        using var gzip = new GZipStream(file,CompressionLevel.Optimal);
        using var writer = new Utf8JsonWriter(gzip); writer.WriteStartArray();
        var paired=Experiment008ANetwork.Create();
        foreach(var history in new[]{"paired","unpaired","reversed"}) {
            var m=history=="unpaired"?Experiment008ANetwork.Create():paired;
            Experiment008ANetwork.Expose(m,history);
            JsonSerializer.Serialize(writer,new {history,readout=new[]{Experiment008ANetwork.Probe(m,0),Experiment008ANetwork.Probe(m,1)},protocol=m.CaptureProtocolSnapshot(),local=m.ReadLocalPlasticityState(),audit=m.ReadAudit()});writer.Flush();
        }
        writer.WriteEndArray(); return 0;
    }
}
