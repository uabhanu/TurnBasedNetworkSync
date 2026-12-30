namespace Runtime.AI
{
  using Commands;
  using State;
  using System;

  public static class ProximityBotEvaluator
  {
    private const int CaptureCountBonus = 4;
    private const int CaptureValueWeight = 20;
    private const int CenterDistancePenalty = 2;
    private const int DoubleFactor = 2;
    private const int FriendlyBuffWeight = 12;
    private const int HighTileConnectivityBonus = 4;
    private const byte HighTileThreshold = 14;
    private const int IndexOffset = 1;
    private const int InitialCount = 0;
    private const int InitialScore = 0;
    private const int LowTileExposurePenalty = 4;
    private const byte LowTileThreshold = 7;
    private const int MaxNeighbourOffset = 1;
    private const int MidTileConnectivityBonus = 2;
    private const int MinGridCoordinate = 0;
    private const int MinNeighbourOffset = -1;
    private const uint NonZeroSeedFallback = 0x6D2B79F5u;
    private const int OneStep = 1;
    private const int SelfOffset = 0;
    private const int ShiftActivePlayer = 8;
    private const int ShiftNextTile = 16;
    private const int ShiftOccupied = 24;
    private const int StartCellIndex = 0;
    private const uint TieBreakSeedSalt = 0x9E3779B9u;
    private const int UncapturableEnemyPenalty = 2;
    private const uint ZeroRemainder = 0u;
    private const uint ZeroSeed = 0u;

    public const byte InvalidCellIndex = byte.MaxValue;
    public const int InvalidCellScore = int.MinValue;

    public static int EvaluateCell(in ProximityGameState state , byte playerId , byte cellIndex , byte tileValue)
    {
      if(cellIndex >= ProximityGameState.TotalCells || !state.IsValidPlayerId(playerId) || tileValue < ProximityGameState.MinTileValue || tileValue > ProximityGameState.MaxTileValue) { return InvalidCellScore; }

      if(state.Owners[cellIndex] != ProximityGameState.EmptyOwner) { return InvalidCellScore; }

      int x = cellIndex % ProximityGameState.Columns;
      int y = cellIndex / ProximityGameState.Columns;
      int score = InitialScore;
      int emptyNeighbourCount = InitialCount;

      for(int dy = MinNeighbourOffset ; dy <= MaxNeighbourOffset ; dy++)
      {
        int ny = y + dy;
        if(ny < MinGridCoordinate || ny >= ProximityGameState.Rows) { continue; }

        for(int dx = MinNeighbourOffset ; dx <= MaxNeighbourOffset ; dx++)
        {
          if(dx == SelfOffset && dy == SelfOffset) { continue; }

          int nx = x + dx;
          if(nx < MinGridCoordinate || nx >= ProximityGameState.Columns) { continue; }

          int nIndex = (ny * ProximityGameState.Columns) + nx;
          byte nOwner = state.Owners[nIndex];

          if(nOwner == ProximityGameState.HoleOwner) { continue; }

          if(nOwner == ProximityGameState.EmptyOwner)
          {
            emptyNeighbourCount += OneStep;
            continue;
          }

          if(nOwner == playerId)
          {
            if(state.Values[nIndex] < ProximityGameState.MaxCellValue) { score += FriendlyBuffWeight; }
          }
          else
          {
            byte enemyValue = state.Values[nIndex];
            if(tileValue > enemyValue) { score += (enemyValue * CaptureValueWeight) + CaptureCountBonus; }
            else { score -= UncapturableEnemyPenalty; }
          }
        }
      }

      int doubleDeltaX = Math.Abs((x * DoubleFactor) - (ProximityGameState.Columns - IndexOffset));
      int doubleDeltaY = Math.Abs((y * DoubleFactor) - (ProximityGameState.Rows - IndexOffset));
      int centerDistance = (doubleDeltaX + doubleDeltaY) / DoubleFactor;

      if(tileValue <= LowTileThreshold) { score -= emptyNeighbourCount * LowTileExposurePenalty; }
      else if(tileValue >= HighTileThreshold) { score += (emptyNeighbourCount * HighTileConnectivityBonus) - (centerDistance * CenterDistancePenalty); }
      else { score += (emptyNeighbourCount * MidTileConnectivityBonus) - centerDistance; }

      return score;
    }

    public static bool TrySelectBestMove(in ProximityGameState state , out byte bestCellIndex)
    {
      bestCellIndex = InvalidCellIndex;

      if(state.MatchPhase == MatchPhase.Completed || !state.IsValidPlayerId(state.ActivePlayerId)) { return false; }

      byte tileValue = state.NextTileValue;
      if(tileValue < ProximityGameState.MinTileValue || tileValue > ProximityGameState.MaxTileValue) { return false; }

      byte activePlayerId = state.ActivePlayerId;
      int bestScore = InvalidCellScore;
      uint tiedBestCount = ZeroSeed;
      XorShift32 tieBreaker = new(ComputeTieBreakSeed(in state));

      for(int cellIndex = StartCellIndex ; cellIndex < ProximityGameState.TotalCells ; cellIndex++)
      {
        if(state.Owners[cellIndex] != ProximityGameState.EmptyOwner) { continue; }

        int cellScore = EvaluateCell(in state , activePlayerId , (byte)cellIndex , tileValue);
        if(cellScore == InvalidCellScore) { continue; }

        if(tiedBestCount == ZeroSeed || cellScore > bestScore)
        {
          bestScore = cellScore;
          bestCellIndex = (byte)cellIndex;
          tiedBestCount = OneStep;
        }
        else if(cellScore == bestScore)
        {
          tiedBestCount += OneStep;
          if(tieBreaker.NextUint() % tiedBestCount == ZeroRemainder) { bestCellIndex = (byte)cellIndex; }
        }
      }

      return tiedBestCount > ZeroSeed;
    }

    public static bool TryBuildMoveCommand(in ProximityGameState state , uint commandId , out PlaceTileCommand command)
    {
      command = default;

      if(!TrySelectBestMove(in state , out byte bestCellIndex)) { return false; }

      command = new() { CommandId = commandId , TargetTick = state.SimulationTick , PlayerId = state.ActivePlayerId , CellIndex = bestCellIndex , TileValue = state.NextTileValue };

      return true;
    }

    private static uint ComputeTieBreakSeed(in ProximityGameState state)
    {
      uint mixed = state.TileDealer.State ^ state.SimulationTick ^ TieBreakSeedSalt;
      mixed ^= (uint)state.ActivePlayerId << ShiftActivePlayer;
      mixed ^= (uint)state.NextTileValue << ShiftNextTile;
      mixed ^= (uint)state.OccupiedCellCount << ShiftOccupied;
      return mixed == ZeroSeed ? NonZeroSeedFallback : mixed;
    }
  }
}