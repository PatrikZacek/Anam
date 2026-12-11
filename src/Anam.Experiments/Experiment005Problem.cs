namespace Anam.Experiments;

/// <summary>Environment-owned problem; threshold values are never sent to neurons.</summary>
public sealed record Experiment005Problem(int Seed, int Index, string Family, byte Left, byte Right)
{
    /// <summary>Oracle available only to the experiment controller.</summary>
    public byte Expected(byte x, byte y) => Family == "xor"
        ? (byte)(((x > Left) ^ (y > Right)) ? 3 : 2)
        : (byte)(2 + (x > Left ? 1 : 0) + (y > Right ? 1 : 0));

    /// <summary>Independent fixed training grid spanning every candidate boundary.</summary>
    public static (byte X, byte Y)[] Training() =>
        (from x in new byte[] { 0, 32, 34, 64, 66, 96, 98, 128, 130, 254 }
         from y in new byte[] { 0, 32, 34, 64, 66, 96, 98, 128, 130, 254 } select (x, y)).ToArray();

    /// <summary>Disjoint odd inputs immediately below and above every relevant boundary.</summary>
    public static (byte X, byte Y)[] Evaluation() =>
        (from x in new byte[] { 1, 31, 33, 63, 65, 95, 97, 127, 129, 255 }
         from y in new byte[] { 1, 31, 33, 63, 65, 95, 97, 127, 129, 255 } select (x, y)).ToArray();
}