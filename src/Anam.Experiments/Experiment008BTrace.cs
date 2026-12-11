using System.IO.Compression;
using System.Text.Json;
namespace Anam.Experiments;
/// <summary>Streaming JSONL evidence writer with exclusive creation; never materializes a study-wide audit.</summary>
public sealed class Experiment008BTrace : IDisposable
{
    private readonly FileStream _file;
    private readonly GZipStream _gzip;
    /// <summary>Opens a new compressed evidence stream.</summary>
    public Experiment008BTrace(string path){_file=new FileStream(path,FileMode.CreateNew);_gzip=new GZipStream(_file,CompressionLevel.Optimal);}
    /// <summary>Appends one bounded record.</summary>
    public void Write<T>(T value){JsonSerializer.Serialize(_gzip,value);_gzip.WriteByte(10);}
    /// <summary>Finalizes the gzip checksum and stream.</summary>
    public void Dispose(){_gzip.Dispose();_file.Dispose();}
}
