namespace Runtime.Transport
{
  using State;
  using System;
  using System.Runtime.InteropServices;

  [StructLayout(LayoutKind.Sequential , Pack = 1)]
  public struct SnapshotResyncPacket : IEquatable<SnapshotResyncPacket>
  {
    public uint AuthoritativeTick;
    public ulong StateHash;
    public ProximityGameState State;

    public readonly bool Equals(SnapshotResyncPacket other) { return AuthoritativeTick == other.AuthoritativeTick && StateHash == other.StateHash && State.Equals(other.State); }

    public readonly override bool Equals(object obj) => obj is SnapshotResyncPacket other && Equals(other);

    public readonly override int GetHashCode() => HashCode.Combine(AuthoritativeTick , StateHash , State);

    public static bool operator ==(SnapshotResyncPacket left , SnapshotResyncPacket right) => left.Equals(right);

    public static bool operator !=(SnapshotResyncPacket left , SnapshotResyncPacket right) => !left.Equals(right);
  }
}