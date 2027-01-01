using System.Buffers.Binary;
using System.Security.Cryptography;
using System.Text;

namespace Anam.Playground.Motion.SixMoves;

// Every draw is a pure function of start, stream name and trial, so one variant
// can never shift the stimuli or random bytes of another.
internal static class Draw
{
    internal static ulong Bits(string start, string stream, int trial) => BinaryPrimitives.ReadUInt64LittleEndian(
        SHA256.HashData(Encoding.ASCII.GetBytes($"{start}/{stream}/{trial}")));
    internal static byte Byte(string s, string stream, int t) => (byte)Bits(s, stream, t);
    internal static int Below(string s, string stream, int t, int n) => (int)(Bits(s, stream, t) % (uint)n);
    internal static double Unit(string s, string stream, int t) => (Bits(s, stream, t) >> 11) / (double)(1UL << 53);
}
