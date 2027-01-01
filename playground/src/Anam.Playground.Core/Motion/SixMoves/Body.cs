using System.Collections.Concurrent;
using Anam.Playground.Motion.Physics;

namespace Anam.Playground.Motion.SixMoves;

internal readonly record struct Command(byte M8, byte M9, byte M10, byte M11);
// Hand positions as bytes in world coordinates, 1 unit = 1 cm.
internal readonly record struct Hands(byte LX, byte LY, byte RX, byte RY)
{
    internal (byte X, byte Y) Arm(int arm) => arm == 0 ? (LX, LY) : (RX, RY);
}

internal static class Body
{
    internal const byte Tolerance = 7;
    internal const int Places = 6;
    // Commands that define the six places. The left arm mirrors the right one.
    internal static readonly Command[] Model =
        [Mirror(-110, -110), Mirror(-60, 110), Mirror(43, 71), Mirror(109, 118), Mirror(-119, 72), Mirror(79, 84)];
    internal static readonly Hands[] Goals = Model.Select(m => Fixed(m).Hands).ToArray();
    static byte U(int v) => unchecked((byte)(sbyte)v);
    static Command Mirror(int a, int b) => new(U(-a), U(-b), U(a), U(b));

    internal static bool At((byte X, byte Y) hand, int arm, int place)
    {
        var g = Goals[place].Arm(arm);
        return Math.Abs(hand.X - g.X) <= Tolerance && Math.Abs(hand.Y - g.Y) <= Tolerance;
    }
    internal static bool Hit(Hands h, int place) => At(h.Arm(0), 0, place) && At(h.Arm(1), 1, place);

    // One second on flat ground at 300 Hz. The four commands stay constant, the other ten are 0.
    internal static (Hands Hands, bool Fell) Fixed(Command c) { var r = Ride(c); return (r.Hands, r.Fell); }
    // The same second with its 21 recorded body poses, one before the first decision and one after each of the 20.
    internal static (Hands Hands, bool Fell, double[][] Frames) Ride(Command c)
    {
        var course = new Course("040", "walk", "paže", 1, 3, .8, .3, 0, [[-20, 0], [20, 0]]);
        var ride = World34.Play(new Plan(course, 300), raw =>
        {
            Array.Clear(raw, 0, 14);
            (raw[8], raw[9], raw[10], raw[11]) = (c.M8, c.M9, c.M10, c.M11);
        }, _ => { }, _ => { });
        var f = ride.Frames[^1];
        static byte X(double v) => (byte)Math.Clamp((int)Math.Round(128 + 100 * v), 0, 255);
        static byte Y(double v) => (byte)Math.Clamp((int)Math.Round(100 * v), 0, 255);
        return (new(X(f[21]), Y(f[22]), X(f[26]), Y(f[27])), ride.FallTick != null, ride.Frames);
    }
    // The ride depends on the four commands only, so each distinct set is simulated once and then reused.
    // The cache holds end points only and is emptied when full, so a long run in a browser stays small.
    internal const int CacheLimit = 40000;
    static readonly ConcurrentDictionary<Command, (Hands, bool)> rides = new();
    internal static (Hands Hands, bool Fell) Play(Command c)
    {
        if (rides.TryGetValue(c, out var known)) return known;
        if (rides.Count >= CacheLimit) rides.Clear();
        return rides[c] = Fixed(c);
    }
    internal static readonly ParallelOptions Workers = new() { MaxDegreeOfParallelism = Math.Max(1, Environment.ProcessorCount - 2) };
}
