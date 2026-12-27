namespace Runtime.Transport
{
  using System;
  using System.Runtime.InteropServices;

  [StructLayout(LayoutKind.Sequential , Pack = 1)]
  public struct StateHashDigestPacket : IEquatable<StateHashDigestPacket>
  {
    public uint SimulationTick;
    public ulong StateHash;
    public byte SenderPlayerId;

    public readonly bool Equals(StateHashDigestPacket other) { return SimulationTick == other.SimulationTick && StateHash == other.StateHash && SenderPlayerId == other.SenderPlayerId; }

    public readonly override bool Equals(object obj) => obj is StateHashDigestPacket other && Equals(other);

    public readonly override int GetHashCode() => HashCode.Combine(SimulationTick , StateHash , SenderPlayerId);

    public static bool operator ==(StateHashDigestPacket left , StateHashDigestPacket right) => left.Equals(right);

    public static bool operator !=(StateHashDigestPacket left , StateHashDigestPacket right) => !left.Equals(right);
  }
}