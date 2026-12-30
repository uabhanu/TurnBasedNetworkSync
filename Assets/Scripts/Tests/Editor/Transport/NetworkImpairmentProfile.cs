namespace Tests.Editor.Transport
{
  using System;

  internal struct NetworkImpairmentProfile : IEquatable<NetworkImpairmentProfile>
  {
    private const uint DefaultSeed = 0x51A3C29Bu;
    private const int DisabledInterval = 0;
    private const int DuplicateEveryFourthPacket = 4;
    private const int JitterTwoTicks = 2;
    private const int LatencyOneTick = 1;
    private const int LossEverySecondUnreliable = 2;
    private const int ZeroTicks = 0;

    public int BaseLatencyTicks;
    public int MaxJitterTicks;
    public int DropEveryNthUnreliable;
    public int DropEveryNthReliable;
    public int DuplicateEveryNthPacket;
    public uint RngSeed;

    public static NetworkImpairmentProfile Ideal => new() { BaseLatencyTicks = ZeroTicks , MaxJitterTicks = ZeroTicks , DropEveryNthUnreliable = DisabledInterval , DropEveryNthReliable = DisabledInterval , DuplicateEveryNthPacket = DisabledInterval , RngSeed = DefaultSeed };

    public static NetworkImpairmentProfile LatencyJitterAndDuplicates => new() { BaseLatencyTicks = LatencyOneTick , MaxJitterTicks = JitterTwoTicks , DropEveryNthUnreliable = DisabledInterval , DropEveryNthReliable = DisabledInterval , DuplicateEveryNthPacket = DuplicateEveryFourthPacket , RngSeed = DefaultSeed };

    public static NetworkImpairmentProfile UnreliableLossWithJitter => new() { BaseLatencyTicks = LatencyOneTick , MaxJitterTicks = JitterTwoTicks , DropEveryNthUnreliable = LossEverySecondUnreliable , DropEveryNthReliable = DisabledInterval , DuplicateEveryNthPacket = DisabledInterval , RngSeed = DefaultSeed };

    public readonly bool Equals(NetworkImpairmentProfile other) => BaseLatencyTicks == other.BaseLatencyTicks && MaxJitterTicks == other.MaxJitterTicks && DropEveryNthUnreliable == other.DropEveryNthUnreliable && DropEveryNthReliable == other.DropEveryNthReliable && DuplicateEveryNthPacket == other.DuplicateEveryNthPacket && RngSeed == other.RngSeed;

    public readonly override bool Equals(object obj) => obj is NetworkImpairmentProfile other && Equals(other);

    public readonly override int GetHashCode() => HashCode.Combine(BaseLatencyTicks , MaxJitterTicks , DropEveryNthUnreliable , DropEveryNthReliable , DuplicateEveryNthPacket , RngSeed);

    public static bool operator ==(NetworkImpairmentProfile left , NetworkImpairmentProfile right) => left.Equals(right);

    public static bool operator !=(NetworkImpairmentProfile left , NetworkImpairmentProfile right) => !left.Equals(right);
  }
}