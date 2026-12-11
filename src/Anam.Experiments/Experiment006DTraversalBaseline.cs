namespace Anam.Experiments;

/// <summary>Independent closed-form systematic traversal for analysis and equivalence tests; never a learner input.</summary>
public static class Experiment006DTraversalBaseline
{
    /// <summary>Returns canonical tokens for one ordinal in the bijective finite space.</summary>
    public static int[] Tokens(int seed, int ordinal)
    {
        if (ordinal is < 0 or >= 3307949) throw new ArgumentOutOfRangeException(nameof(ordinal));
        var d0 = ordinal % 149; var d1 = ordinal / 149 % 149; var d2 = ordinal / (149 * 149);
        return [(d0 + seed % 149) % 149, (d1 + 37 * d0 + seed / 149 % 149) % 149,
            (d2 + 73 * d0 + 19 * d1 + seed / (149 * 149) % 149) % 149];
    }
}
