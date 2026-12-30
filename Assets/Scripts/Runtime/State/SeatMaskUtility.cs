namespace Runtime.State
{
  public static class SeatMaskUtility
  {
    private const int BitShiftBase = 1;
    private const byte PeerIdBitOffset = 1;
    private const byte UnassignedPlayerId = 0;
    private const byte ZeroCount = 0;

    public const byte EmptyMask = 0;

    public static byte CreateSeatBit(byte playerId)
    {
      if(playerId < ProximityGameState.Player1Id || playerId > ProximityGameState.MaxPlayerCount) { return EmptyMask; }

      return (byte)(BitShiftBase << (playerId - PeerIdBitOffset));
    }

    public static byte CreateAllSeatsMask(byte playerCount)
    {
      byte clamped = ProximityGameState.ClampPlayerCount(playerCount);
      return (byte)((BitShiftBase << clamped) - BitShiftBase);
    }

    public static bool IsSeatSet(byte seatMask , byte playerId)
    {
      byte bit = CreateSeatBit(playerId);
      return bit != EmptyMask && (seatMask & bit) != EmptyMask;
    }

    public static byte CountSeats(byte seatMask , byte playerCount)
    {
      byte clamped = ProximityGameState.ClampPlayerCount(playerCount);
      byte count = ZeroCount;

      for(byte seat = ProximityGameState.Player1Id ; seat <= clamped ; seat++)
      {
        if(IsSeatSet(seatMask , seat)) { count++; }
      }

      return count;
    }

    public static byte BuildSinglePlayerAiMask(byte playerCount , byte humanPlayerId = ProximityGameState.Player1Id)
    {
      byte clamped = ProximityGameState.ClampPlayerCount(playerCount);
      byte allSeats = CreateAllSeatsMask(clamped);
      byte humanBit = CreateSeatBit(humanPlayerId);

      if(humanBit == EmptyMask || (allSeats & humanBit) == EmptyMask) { humanBit = CreateSeatBit(ProximityGameState.Player1Id); }

      return (byte)(allSeats & ~humanBit);
    }

    public static byte ComputeAutoFillAiMask(byte targetPlayerCount , byte occupiedHumanMask)
    {
      byte clamped = ProximityGameState.ClampPlayerCount(targetPlayerCount);
      byte allSeats = CreateAllSeatsMask(clamped);
      return (byte)(allSeats & ~occupiedHumanMask);
    }

    public static byte SanitiseAiMask(byte aiSeatMask , byte playerCount , byte hostPlayerId)
    {
      byte clamped = ProximityGameState.ClampPlayerCount(playerCount);
      byte allSeats = CreateAllSeatsMask(clamped);
      byte hostBit = CreateSeatBit(hostPlayerId);
      return (byte)(aiSeatMask & allSeats & ~hostBit);
    }

    public static bool IsValidAiMask(byte aiSeatMask , byte playerCount , byte hostPlayerId , byte assignedPlayerId = UnassignedPlayerId)
    {
      if(playerCount < ProximityGameState.MinPlayerCount || playerCount > ProximityGameState.MaxPlayerCount) { return false; }

      byte allSeats = CreateAllSeatsMask(playerCount);
      if((aiSeatMask & ~allSeats) != EmptyMask) { return false; }

      if(IsSeatSet(aiSeatMask , hostPlayerId)) { return false; }

      if(assignedPlayerId != UnassignedPlayerId && IsSeatSet(aiSeatMask , assignedPlayerId)) { return false; }

      return true;
    }
  }
}