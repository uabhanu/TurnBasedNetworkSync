namespace Runtime.State
{
  public static class ProximityStateHasher
  {
    private const uint ByteMask = 0xFFu;
    private const ulong FnvOffsetBasis64 = 14695981039346656037UL;
    private const ulong FnvPrime64 = 1099511628211UL;
    private const int ShiftOneByte = 8;
    private const int ShiftThreeBytes = 24;
    private const int ShiftTwoBytes = 16;
    private const int StartIndex = 0;

    public static ulong ComputeHash(in ProximityGameState state)
    {
      unchecked
      {
        ulong hash = FnvOffsetBasis64;

        hash = MixUInt(hash , state.SimulationTick);
        hash = MixByte(hash , state.PlayerCount);
        hash = MixByte(hash , state.ActivePlayerId);
        hash = MixByte(hash , state.NextTileValue);
        hash = MixByte(hash , (byte)state.MatchPhase);
        hash = MixByte(hash , state.OccupiedCellCount);
        hash = MixByte(hash , state.TileBudget);
        hash = MixByte(hash , state.TilesDealt);
        hash = MixByte(hash , state.TilesPlaced);
        hash = MixByte(hash , state.HoleCount);
        hash = MixByte(hash , (byte)state.RuleFlags);
        hash = MixByte(hash , state.TilesPerPlayer);
        hash = MixUInt(hash , state.TileDealer.State);
        hash = MixUInt(hash , state.TurnPrng.State);

        for(int playerIndex = StartIndex ; playerIndex < ProximityGameState.MaxPlayerCount ; playerIndex++)
        {
          hash = MixByte(hash , state.PlayerDeckCursors[playerIndex]);
          hash = MixUShort(hash , state.Scores[playerIndex]);
          hash = MixUShort(hash , state.BuffUps[playerIndex]);
          hash = MixUShort(hash , state.Captures[playerIndex]);
          hash = MixUShort(hash , state.Losses[playerIndex]);
        }

        for(int cellIndex = StartIndex ; cellIndex < ProximityGameState.TotalCells ; cellIndex++)
        {
          hash = MixByte(hash , state.Owners[cellIndex]);
          hash = MixByte(hash , state.Values[cellIndex]);
          hash = MixByte(hash , state.PlayerDecks[cellIndex]);
        }

        return hash;
      }
    }

    private static ulong MixByte(ulong hash , byte value)
    {
      unchecked
      {
        hash ^= value;
        hash *= FnvPrime64;
        return hash;
      }
    }

    private static ulong MixUShort(ulong hash , ushort value)
    {
      hash = MixByte(hash , (byte)(value & ByteMask));
      hash = MixByte(hash , (byte)((value >> ShiftOneByte) & ByteMask));
      return hash;
    }

    private static ulong MixUInt(ulong hash , uint value)
    {
      hash = MixByte(hash , (byte)(value & ByteMask));
      hash = MixByte(hash , (byte)((value >> ShiftOneByte) & ByteMask));
      hash = MixByte(hash , (byte)((value >> ShiftTwoBytes) & ByteMask));
      hash = MixByte(hash , (byte)((value >> ShiftThreeBytes) & ByteMask));
      return hash;
    }
  }
}