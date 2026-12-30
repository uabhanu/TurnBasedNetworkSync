namespace Runtime.Lobby
{
  using State;
  using System;
  using System.Runtime.InteropServices;

  [StructLayout(LayoutKind.Sequential , Pack = 1)]
  public struct RoomSeatRoster : IEquatable<RoomSeatRoster>
  {
    private const byte ZeroCount = 0;

    public byte AssignedPeerId;
    public byte HostPeerId;
    public byte MaxPlayerCount;
    public byte OccupiedSeatMask;
    public byte ReadySeatMask;
    public LobbyRoomPhase Phase;

    public readonly bool IsAssigned => AssignedPeerId >= ProximityGameState.Player1Id && AssignedPeerId <= ProximityGameState.MaxPlayerCount;

    public readonly bool IsHost => IsAssigned && AssignedPeerId == HostPeerId;

    public readonly byte OccupiedPlayerCount => SeatMaskUtility.CountSeats(OccupiedSeatMask , ProximityGameState.MaxPlayerCount);

    public readonly bool AreAllOccupiedSeatsReady => OccupiedPlayerCount > ZeroCount && (OccupiedSeatMask & ReadySeatMask) == OccupiedSeatMask;

    public readonly bool AreAllSeatedPlayersReady => OccupiedPlayerCount >= ProximityGameState.MinPlayerCount && AreAllOccupiedSeatsReady;

    public readonly bool IsSeatOccupied(byte peerId) => SeatMaskUtility.IsSeatSet(OccupiedSeatMask , peerId);

    public readonly bool IsSeatReady(byte peerId) => SeatMaskUtility.IsSeatSet(ReadySeatMask , peerId);

    public static byte CreateSeatBit(byte peerId) => SeatMaskUtility.CreateSeatBit(peerId);

    public readonly bool Equals(RoomSeatRoster other) => AssignedPeerId == other.AssignedPeerId && HostPeerId == other.HostPeerId && MaxPlayerCount == other.MaxPlayerCount && OccupiedSeatMask == other.OccupiedSeatMask && ReadySeatMask == other.ReadySeatMask && Phase == other.Phase;

    public readonly override bool Equals(object obj) => obj is RoomSeatRoster other && Equals(other);

    public readonly override int GetHashCode() => HashCode.Combine(AssignedPeerId , HostPeerId , MaxPlayerCount , OccupiedSeatMask , ReadySeatMask , Phase);

    public static bool operator ==(RoomSeatRoster left , RoomSeatRoster right) => left.Equals(right);

    public static bool operator !=(RoomSeatRoster left , RoomSeatRoster right) => !left.Equals(right);
  }
}