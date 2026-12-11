using System.IO.Compression;
using System.Text.Json;

namespace Anam.Experiments;

/// <summary>Streams complete evidence one bounded operation at a time without dropping VM audit records.</summary>
public sealed class Experiment008C1BTrace : IDisposable
{
    private readonly StreamWriter _writer;
    /// <summary>Creates a new deterministic gzip JSONL stream.</summary>
    public Experiment008C1BTrace(string path) => _writer = new(new GZipStream(new FileStream(path, FileMode.CreateNew), CompressionLevel.Optimal));
    /// <summary>Serializes a bounded operation, never the full study in memory.</summary>
    public void Write(object value) => _writer.WriteLine(JsonSerializer.Serialize(value));
    /// <summary>Completes the gzip member.</summary>
    public void Dispose() => _writer.Dispose();
}
