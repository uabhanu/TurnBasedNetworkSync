namespace Runtime.Transport
{
  using System;
  using System.Runtime.InteropServices;

  [StructLayout(LayoutKind.Sequential , Pack = 1)]
  public struct MatchHandshakePacket : IEquatable<MatchHandshakePacket>
  {
    public uint MatchSeed;
    public byte PlayerCount;
    public byte AssignedPlayerId;
    public byte TileBudget;
    public byte HostPlayerId;

    public readonly bool Equals(MatchHandshakePacket other) { return MatchSeed == other.MatchSeed && PlayerCount == other.PlayerCount && AssignedPlayerId == other.AssignedPlayerId && TileBudget == other.TileBudget && HostPlayerId == other.HostPlayerId; }

    public readonly override bool Equals(object obj) => obj is MatchHandshakePacket other && Equals(other);

    public readonly override int GetHashCode() => HashCode.Combine(MatchSeed , PlayerCount , AssignedPlayerId , TileBudget , HostPlayerId);

    public static bool operator ==(MatchHandshakePacket left , MatchHandshakePacket right) => left.Equals(right);

    public static bool operator !=(MatchHandshakePacket left , MatchHandshakePacket right) => !left.Equals(right);
  }
}