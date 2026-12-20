namespace Runtime.State
{
  using System;
  using System.Runtime.InteropServices;

  [StructLayout(LayoutKind.Sequential , Pack = 1)]
  public struct XorShift32 : IEquatable<XorShift32>
  {
    public const uint DefaultSeed = 2463534242u;

    private const uint InclusiveRangeOffset = 1u;
    private const int ShiftLeft1 = 13;
    private const int ShiftLeft2 = 5;
    private const int ShiftRight = 17;
    private const uint UninitialisedSeed = 0u;

    public uint State;

    public XorShift32(uint seed) { State = seed == UninitialisedSeed ? DefaultSeed : seed; }

    public uint NextUint()
    {
      uint x = State == UninitialisedSeed ? DefaultSeed : State;
      x ^= x << ShiftLeft1;
      x ^= x >> ShiftRight;
      x ^= x << ShiftLeft2;
      State = x;
      return x;
    }

    public byte NextTileValue()
    {
      uint range = (uint)(ProximityGameState.MaxTileValue - ProximityGameState.MinTileValue) + InclusiveRangeOffset;
      uint sample = NextUint();
      return (byte)(ProximityGameState.MinTileValue + (sample % range));
    }

    public readonly bool Equals(XorShift32 other) { return State == other.State; }

    public readonly override bool Equals(object obj) => obj is XorShift32 other && Equals(other);

    public readonly override int GetHashCode() => State.GetHashCode();

    public static bool operator ==(XorShift32 left , XorShift32 right) => left.Equals(right);

    public static bool operator !=(XorShift32 left , XorShift32 right) => !left.Equals(right);
  }
}