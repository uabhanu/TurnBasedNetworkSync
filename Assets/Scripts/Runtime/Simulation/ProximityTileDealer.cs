namespace Runtime.Simulation
{
  using State;

  public static class ProximityTileDealer
  {
    private const byte ZeroRemainingTiles = 0;

    public static byte ResolveDeckCapacity(byte requestedTileBudget)
    {
      if(requestedTileBudget == ProximityGameState.UnlimitedTileBudget || requestedTileBudget > ProximityGameState.TotalCells) { return ProximityGameState.TotalCells; }

      return requestedTileBudget;
    }

    public static byte ResolveFairDeckCapacity(byte playerCount , byte requestedTileBudget = ProximityGameState.UnlimitedTileBudget)
    {
      byte effectivePlayerCount = ProximityGameState.ClampPlayerCount(playerCount);
      byte baseCapacity = ResolveDeckCapacity(requestedTileBudget);

      if(baseCapacity < effectivePlayerCount) { return effectivePlayerCount; }

      return (byte)(baseCapacity - (baseCapacity % effectivePlayerCount));
    }

    public static byte GetTilesPerPlayer(byte playerCount , byte requestedTileBudget = ProximityGameState.UnlimitedTileBudget)
    {
      byte effectivePlayerCount = ProximityGameState.ClampPlayerCount(playerCount);
      return (byte)(ResolveFairDeckCapacity(effectivePlayerCount , requestedTileBudget) / effectivePlayerCount);
    }

    public static byte GetRemainingDeckTiles(in ProximityGameState state)
    {
      byte deckCapacity = ResolveDeckCapacity(state.TileBudget);
      return state.TilesDealt >= deckCapacity ? ZeroRemainingTiles : (byte)(deckCapacity - state.TilesDealt);
    }

    public static bool IsDeckExhausted(in ProximityGameState state) => GetRemainingDeckTiles(in state) == ZeroRemainingTiles;

    public static bool TryDealNextTile(ref ProximityGameState state , out byte dealtTile) => state.TryDrawNextTile(out dealtTile);
  }
}