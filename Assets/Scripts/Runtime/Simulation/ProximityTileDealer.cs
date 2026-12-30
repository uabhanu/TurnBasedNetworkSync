namespace Runtime.Simulation
{
  using State;
  using System;

  public static class ProximityTileDealer
  {
    private const uint HolePrngSalt = 0xC2B2AE35u;
    private const int LastElementOffset = 1;
    private const int OneElement = 1;
    private const int StartIndex = 0;
    private const int ZeroCount = 0;
    private const byte ZeroRemainingTiles = 0;

    public static byte ResolveDeckCapacity(byte requestedTileBudget) => ResolveDeckCapacity(requestedTileBudget , ProximityGameState.TotalCells);

    public static byte ResolveDeckCapacity(byte requestedTileBudget , byte playableCellCount)
    {
      byte maxCells = playableCellCount > ProximityGameState.TotalCells ? (byte)ProximityGameState.TotalCells : playableCellCount;
      if(requestedTileBudget == ProximityGameState.UnlimitedTileBudget || requestedTileBudget > maxCells) { return maxCells; }

      return requestedTileBudget;
    }

    public static byte ResolveFairDeckCapacity(byte playerCount , byte requestedTileBudget = ProximityGameState.UnlimitedTileBudget) => ResolveFairDeckCapacity(playerCount , requestedTileBudget , ProximityGameState.TotalCells);

    public static byte ResolveFairDeckCapacity(byte playerCount , byte requestedTileBudget , byte playableCellCount)
    {
      byte effectivePlayerCount = ProximityGameState.ClampPlayerCount(playerCount);
      byte baseCapacity = ResolveDeckCapacity(requestedTileBudget , playableCellCount);

      if(baseCapacity < effectivePlayerCount) { return effectivePlayerCount; }

      return (byte)(baseCapacity - (baseCapacity % effectivePlayerCount));
    }

    public static byte GetTilesPerPlayer(byte playerCount , byte requestedTileBudget = ProximityGameState.UnlimitedTileBudget) => GetTilesPerPlayer(playerCount , requestedTileBudget , ProximityGameState.TotalCells);

    public static byte GetTilesPerPlayer(byte playerCount , byte requestedTileBudget , byte playableCellCount)
    {
      byte effectivePlayerCount = ProximityGameState.ClampPlayerCount(playerCount);
      return (byte)(ResolveFairDeckCapacity(effectivePlayerCount , requestedTileBudget , playableCellCount) / effectivePlayerCount);
    }

    public static byte GetRemainingDeckTiles(in ProximityGameState state) => state.RemainingDeckTiles;

    public static bool IsDeckExhausted(in ProximityGameState state) => GetRemainingDeckTiles(in state) == ZeroRemainingTiles;

    public static bool TryDealNextTile(ref ProximityGameState state , out byte dealtTile) => state.TryDrawNextTile(out dealtTile);

    public static byte CarveBoardHoles(ref ProximityGameState state , uint seed , MatchRulesConfig rules)
    {
      MatchRulesConfig sanitised = rules.Sanitised();
      if(!sanitised.IsHolesEnabled || sanitised.MaxHoleCount == ZeroRemainingTiles)
      {
        state.HoleCount = ZeroRemainingTiles;
        return ZeroRemainingTiles;
      }

      int minStep = sanitised.MinHoleCount / MatchRulesConfig.HoleCountStep;
      int maxStep = sanitised.MaxHoleCount / MatchRulesConfig.HoleCountStep;
      uint stepRange = (uint)((maxStep - minStep) + OneElement);

      XorShift32 holePrng = new(seed ^ HolePrngSalt);
      int chosenStep = minStep + (int)(holePrng.NextUint() % stepRange);
      byte holeCount = (byte)(chosenStep * MatchRulesConfig.HoleCountStep);

      if(holeCount == ZeroRemainingTiles)
      {
        state.HoleCount = ZeroRemainingTiles;
        return ZeroRemainingTiles;
      }

      Span<byte> cellPool = stackalloc byte[ProximityGameState.TotalCells];
      for(int i = StartIndex ; i < ProximityGameState.TotalCells ; i++) { cellPool[i] = (byte)i; }

      for(int i = StartIndex ; i < holeCount ; i++)
      {
        int swapIndex = i + (int)(holePrng.NextUint() % (uint)(ProximityGameState.TotalCells - i));
        byte chosenCell = cellPool[swapIndex];
        cellPool[swapIndex] = cellPool[i];
        cellPool[i] = chosenCell;

        state.Owners[chosenCell] = ProximityGameState.HoleOwner;
        state.Values[chosenCell] = ProximityGameState.NoTileValue;
      }

      state.HoleCount = holeCount;
      return holeCount;
    }

    public static void InitialiseBalancedDecks(ref ProximityGameState state)
    {
      byte playerCount = state.EffectivePlayerCount;
      byte playableCells = state.PlayableCellCount;
      byte deckCapacity = state.TileBudget == ProximityGameState.UnlimitedTileBudget ? ResolveFairDeckCapacity(playerCount , ProximityGameState.UnlimitedTileBudget , playableCells) : ResolveDeckCapacity(state.TileBudget , playableCells);

      byte tilesPerPlayer = (byte)((deckCapacity + playerCount - OneElement) / playerCount);
      if(tilesPerPlayer == ZeroRemainingTiles)
      {
        state.TilesPerPlayer = ZeroRemainingTiles;
        return;
      }

      int fullSetCount = tilesPerPlayer / ProximityGameState.MaxTileValue;
      int remainderCount = tilesPerPlayer % ProximityGameState.MaxTileValue;

      Span<byte> baseDeck = stackalloc byte[tilesPerPlayer];
      int writeIndex = StartIndex;

      for(int setIndex = StartIndex ; setIndex < fullSetCount ; setIndex++)
      {
        for(byte tileValue = ProximityGameState.MinTileValue ; tileValue <= ProximityGameState.MaxTileValue ; tileValue++)
        {
          baseDeck[writeIndex] = tileValue;
          writeIndex += OneElement;
        }
      }

      if(remainderCount > ZeroCount)
      {
        Span<byte> remainderPool = stackalloc byte[ProximityGameState.MaxTileValue];
        for(int i = StartIndex ; i < ProximityGameState.MaxTileValue ; i++) { remainderPool[i] = (byte)(ProximityGameState.MinTileValue + i); }

        for(int i = StartIndex ; i < remainderCount ; i++)
        {
          int swapIndex = i + (int)(state.TileDealer.NextUint() % (uint)(ProximityGameState.MaxTileValue - i));
          byte chosenValue = remainderPool[swapIndex];
          remainderPool[swapIndex] = remainderPool[i];
          remainderPool[i] = chosenValue;

          baseDeck[writeIndex] = chosenValue;
          writeIndex += OneElement;
        }
      }

      state.TilesPerPlayer = tilesPerPlayer;
      state.PlayerDeckCursors.Clear();

      Span<byte> playerDeck = stackalloc byte[tilesPerPlayer];
      for(int playerIndex = StartIndex ; playerIndex < playerCount ; playerIndex++)
      {
        baseDeck.CopyTo(playerDeck);

        for(int i = tilesPerPlayer - LastElementOffset ; i > StartIndex ; i--)
        {
          int swapIndex = (int)(state.TileDealer.NextUint() % (uint)(i + OneElement));
          byte swapTemp = playerDeck[i];
          playerDeck[i] = playerDeck[swapIndex];
          playerDeck[swapIndex] = swapTemp;
        }

        int deckOffset = playerIndex * tilesPerPlayer;
        for(int i = StartIndex ; i < tilesPerPlayer ; i++) { state.PlayerDecks[deckOffset + i] = playerDeck[i]; }
      }
    }
  }
}