namespace Runtime.Lobby
{
  using System;
  using System.Runtime.InteropServices;

  [StructLayout(LayoutKind.Sequential , Pack = 1)]
  public struct RoomRejoinAck : IEquatable<RoomRejoinAck>
  {
    public byte AssignedPeerId;
    public byte HostPeerId;
    public byte MaxPlayerCount;
    public LobbyRoomPhase Phase;

    public readonly bool Equals(RoomRejoinAck other) => AssignedPeerId == other.AssignedPeerId && HostPeerId == other.HostPeerId && MaxPlayerCount == other.MaxPlayerCount && Phase == other.Phase;

    public readonly override bool Equals(object obj) => obj is RoomRejoinAck other && Equals(other);

    public readonly override int GetHashCode() => HashCode.Combine(AssignedPeerId , HostPeerId , MaxPlayerCount , Phase);

    public static bool operator ==(RoomRejoinAck left , RoomRejoinAck right) => left.Equals(right);

    public static bool operator !=(RoomRejoinAck left , RoomRejoinAck right) => !left.Equals(right);
  }
}