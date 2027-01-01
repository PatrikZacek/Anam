namespace Anam.Playground.Motion.Physics;

internal sealed record Plan(Course Course, int Deadline, int? WeakMotor = null, double Strength = 1);

internal sealed record World34Result(
    int Side, double Target, double Friction, double[][] Ground, int Deadline,
    bool Success, int? CrossTick, int? FallTick, double X1, double End, double Peak,
    int Stable, int Probes, int LongestTicks, double[][] Frames, int[][] Landings,
    string Motors, int? WeakMotor, double Strength);

internal static class World34
{
    internal const int TrainingSeed = 330001, TestSeed = 340002;
    internal const double ReducedTorque = 0.75;
    public static Plan[] Training() => Courses(TrainingSeed, [null, 0, null, 3, null, 4, null, 7], false);
    public static Plan[] Tests() => Courses(TestSeed, [1, 2, 5, 6], true);

    // Keep the 033 training RNG order, terrain pairs and deadline permutation.
    // Test blocks repeat the first six courses in the last six slots, matching
    // both duration and terrain while preserving the original 24-slot budget.
    static Plan[] Courses(int seed, int?[] motors, bool paired)
    {
        var rng = new Random(seed);
        double Range(double lo, double hi) => lo + (hi - lo) * rng.NextDouble();
        var plans = new List<Plan>();
        foreach (var motor in motors)
        {
            var ends = Slots034.Schedule();
            rng.Shuffle(ends);
            double strength = motor.HasValue ? ReducedTorque : 1;
            var middle = new List<Plan>();
            var repeated = new List<Plan>();
            // Twelve copies of 2100 from the schedule pay for two passes of
            // the same six tracks. The twelve remaining durations stay intact.
            if (paired)
            {
                var slots = ends.ToList();
                for (int i = 0; i < 12; i++)
                    if (!slots.Remove(2100)) throw new InvalidDataException("Missing paired duration");
                ends = slots.ToArray();
            }
            for (int i = 0; i < (paired ? 9 : 12); i++)
            {
                double x = Range(.85, 1.10), h = Range(.05, .085), d = Math.Round(Range(1.7, 3.8), 3);
                double mu = i % 4 < 2 ? Range(.58, .81) : Range(.81, 1.04);
                foreach (int side in new[] { 1, -1 })
                {
                    double[][] ground = i % 2 == 0 ? [[-20, 0], [20, 0]] :
                        [[-20, 0], [x-.22, 0], [x, h], [x+.22, h], [x+.47, 0], [20, 0]];
                    if (side < 0) ground = ground.Reverse().Select(q => new[] { -q[0], q[1] }).ToArray();
                    var id = $"p{plans.Count + middle.Count + repeated.Count + 1}";
                    var course = new Course(id, "walk", "maják", side, d * side, mu, .30, 0, ground);
                    if (paired && i < 3) repeated.Add(new(course, 2100, motor, strength));
                    else middle.Add(new(course, ends[middle.Count], motor, strength));
                }
            }
            var batch = middle.ToArray();
            rng.Shuffle(batch);
            var pair = repeated.ToArray();
            if (paired) rng.Shuffle(pair);
            var block = pair.Concat(batch).Concat(pair).ToArray();
            if (block.Length != 24 || block.Sum(x => x.Course.Side) != 0 ||
                !block.Select(x => x.Deadline).Order().SequenceEqual(Slots034.Schedule().Order()))
                throw new InvalidDataException("Unbalanced block");
            plans.AddRange(block);
        }
        return plans.ToArray();
    }

    // Only the 32 sensor bytes and the first-crossing event reach the controller.
    // No persistent simulator scratch bytes and no writable aliases to the body.
    public static World34Result Play(Plan plan, Action<byte[]> act, Action<int> crossing, Action<byte[]> finish)
    {
        var c = plan.Course;
        if (c.Task != "walk" || c.Side is not (-1 or 1) || !(c.Side * c.Target > 0) ||
            plan.Deadline is < 300 or > 2100 || plan.WeakMotor is < 0 or > 7 ||
            !(plan.Strength > 0 && plan.Strength <= 1) || (plan.WeakMotor is null && plan.Strength != 1))
            throw new ArgumentException("Invalid beacon course", nameof(plan));
        var world = new World(c, true) {
            Deadline = plan.Deadline, WeakMotor = plan.WeakMotor, Strength = plan.Strength
        };
        int? crossed = null;
        int calls = 0;
        world.Crossing = tick => {
            if (crossed.HasValue || tick != world.Ticks || tick > plan.Deadline)
                throw new InvalidDataException("Duplicate or mistimed crossing");
            crossed = tick;
            crossing(tick);
        };
        static byte[] Sample(byte[] state)
        {
            var sample = new byte[64];
            state.AsSpan(32, 32).CopyTo(sample.AsSpan(32));
            return sample;
        }
        var result = world.Play(state => {
            var sample = Sample(state);
            act(sample);
            sample.AsSpan(0, 14).CopyTo(state);
            calls++;
        });
        finish(Sample(world.FinalSensors()));
        if (world.Ticks != plan.Deadline || calls != (plan.Deadline + 14) / 15 ||
            result.Frames?.Count != calls + 1 || result.Success != crossed.HasValue ||
            result.Success != (world.Peak >= Math.Abs(c.Target)) ||
            crossed != (world.FirstCross is double time ? (int?)Math.Round(time * 300) : null))
            throw new InvalidDataException("Invalid clock or scoring");
        return new(c.Side, c.Target, c.Friction, c.Ground, plan.Deadline, result.Success, crossed,
            world.FallTick, world.XAtOneSecond, result.End, world.Peak, world.StableTicks, world.ProbeTicks,
            world.LongestTicks, result.Frames!.ToArray(), world.Landings, result.MotorLog!,
            plan.WeakMotor, plan.Strength);
    }
}
