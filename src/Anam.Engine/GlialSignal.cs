namespace Anam.Engine;

/// <summary>Identity-bound, expiring retention advice; never contains program bytes or publication authority.</summary>
public readonly record struct GlialSignal(ushort Candidate, bool Protect, bool Release)
{
    /// <summary>Binds advice to current VM record births. Reused slots never inherit an old identity's lease.</summary>
    public byte EncodeForArchive(ushort currentCandidate, ushort firstBirth, ushort secondBirth, byte occupancy)
    {
        if (occupancy > 2) throw new ArgumentOutOfRangeException(nameof(occupancy));
        if (!Protect || Candidate == 0) return 0;
        byte packet = Candidate == currentCandidate ? (byte)4 : (byte)0;
        if (occupancy > 0 && Candidate == firstBirth) packet |= 1;
        if (occupancy > 1 && Candidate == secondBirth) packet |= 2;
        return packet;
    }
}
