namespace Runtime.Lobby
{
  using State;
  using System;
  using System.Runtime.InteropServices;

  [StructLayout(LayoutKind.Sequential , Pack = 1)]
  public struct RoomSeatRoster : IEquatable<RoomSeatRoster>
  {
    private const int BitShiftBase = 1;
    private const byte PeerIdBitOffset = 1;
    private const byte ZeroCount = 0;
    private const byte ZeroMask = 0;

    public byte AssignedPeerId;
    public byte HostPeerId;
    public byte MaxPlayerCount;
    public byte OccupiedSeatMask;
    public byte ReadySeatMask;
    public LobbyRoomPhase Phase;

    public readonly bool IsAssigned => AssignedPeerId >= ProximityGameState.Player1Id && AssignedPeerId <= ProximityGameState.MaxPlayerCount;

    public readonly bool IsHost => IsAssigned && AssignedPeerId == HostPeerId;

    public readonly byte OccupiedPlayerCount
    {
      get
      {
        byte count = ZeroCount;
        for(byte peerId = ProximityGameState.Player1Id ; peerId <= ProximityGameState.MaxPlayerCount ; peerId++)
        {
          if(IsSeatOccupied(peerId)) { count++; }
        }

        return count;
      }
    }

    public readonly bool AreAllSeatedPlayersReady => OccupiedPlayerCount >= ProximityGameState.MinPlayerCount && (OccupiedSeatMask & ReadySeatMask) == OccupiedSeatMask;

    public readonly bool IsSeatOccupied(byte peerId) => IsBitSet(OccupiedSeatMask , peerId);

    public readonly bool IsSeatReady(byte peerId) => IsBitSet(ReadySeatMask , peerId);

    public static byte CreateSeatBit(byte peerId)
    {
      if(peerId < ProximityGameState.Player1Id || peerId > ProximityGameState.MaxPlayerCount) { return ZeroMask; }

      return (byte)(BitShiftBase << (peerId - PeerIdBitOffset));
    }

    public readonly bool Equals(RoomSeatRoster other) => AssignedPeerId == other.AssignedPeerId && HostPeerId == other.HostPeerId && MaxPlayerCount == other.MaxPlayerCount && OccupiedSeatMask == other.OccupiedSeatMask && ReadySeatMask == other.ReadySeatMask && Phase == other.Phase;

    public readonly override bool Equals(object obj) => obj is RoomSeatRoster other && Equals(other);

    public readonly override int GetHashCode() => HashCode.Combine(AssignedPeerId , HostPeerId , MaxPlayerCount , OccupiedSeatMask , ReadySeatMask , Phase);

    public static bool operator ==(RoomSeatRoster left , RoomSeatRoster right) => left.Equals(right);

    public static bool operator !=(RoomSeatRoster left , RoomSeatRoster right) => !left.Equals(right);

    private static bool IsBitSet(byte mask , byte peerId)
    {
      byte bit = CreateSeatBit(peerId);
      return bit != ZeroMask && (mask & bit) != ZeroMask;
    }
  }
}