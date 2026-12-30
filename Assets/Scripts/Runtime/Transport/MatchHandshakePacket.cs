namespace Runtime.Transport
{
  using State;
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
    public MatchRuleFlags RuleFlags;
    public byte MinHoleCount;
    public byte MaxHoleCount;
    public byte AiSeatMask;

    public readonly bool Equals(MatchHandshakePacket other) { return MatchSeed == other.MatchSeed && PlayerCount == other.PlayerCount && AssignedPlayerId == other.AssignedPlayerId && TileBudget == other.TileBudget && HostPlayerId == other.HostPlayerId && RuleFlags == other.RuleFlags && MinHoleCount == other.MinHoleCount && MaxHoleCount == other.MaxHoleCount && AiSeatMask == other.AiSeatMask; }

    public readonly override bool Equals(object obj) => obj is MatchHandshakePacket other && Equals(other);

    public readonly override int GetHashCode() => HashCode.Combine(HashCode.Combine(MatchSeed , PlayerCount , AssignedPlayerId , TileBudget) , HashCode.Combine(HostPlayerId , RuleFlags , MinHoleCount , MaxHoleCount) , AiSeatMask);

    public static bool operator ==(MatchHandshakePacket left , MatchHandshakePacket right) => left.Equals(right);

    public static bool operator !=(MatchHandshakePacket left , MatchHandshakePacket right) => !left.Equals(right);
  }
}