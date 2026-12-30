namespace Runtime.Simulation
{
  using Commands;
  using State;

  public static class ProximityRuleset
  {
    private const byte BitShiftBase = 1;
    private const byte EmptyMask = 0;
    private const ushort InitialWinningScore = 0;
    private const byte PlayerIdIncrement = 1;
    private const byte PlayerIdIndexOffset = 1;
    private const byte SingleTiedPlayerCount = 1;
    private const byte ZeroTiedPlayerCount = 0;

    public static MoveValidationResult ValidateMove(in ProximityGameState state , in PlaceTileCommand command)
    {
      if(state.MatchPhase == MatchPhase.Completed) { return MoveValidationResult.MatchCompleted; }

      if(!state.IsValidPlayerId(command.PlayerId)) { return MoveValidationResult.InvalidPlayer; }

      if(command.PlayerId != state.ActivePlayerId) { return MoveValidationResult.WrongTurn; }

      if(command.CellIndex >= ProximityGameState.TotalCells) { return MoveValidationResult.CellOutOfBounds; }

      if(command.TileValue < ProximityGameState.MinTileValue || command.TileValue > ProximityGameState.MaxTileValue) { return MoveValidationResult.InvalidTileValue; }

      byte cellOwner = state.Owners[command.CellIndex];
      if(cellOwner == ProximityGameState.HoleOwner) { return MoveValidationResult.CellBlockedByHole; }

      if(cellOwner != ProximityGameState.EmptyOwner) { return MoveValidationResult.CellOccupied; }

      return MoveValidationResult.Valid;
    }

    public static bool ShouldCompleteMatch(in ProximityGameState state) { return state.IsBoardFull || state.IsTileBudgetExhausted || state.AreAllPlayerDecksDepleted; }

    public static MatchOutcome EvaluateMatchOutcome(in ProximityGameState state)
    {
      if(state.MatchPhase != MatchPhase.Completed) { return new(state.MatchPhase , MatchOutcome.NoWinnerPlayerId , InitialWinningScore , false , EmptyMask , ZeroTiedPlayerCount); }

      byte effectivePlayerCount = state.EffectivePlayerCount;
      ushort highestScore = InitialWinningScore;
      byte candidateWinnerId = MatchOutcome.NoWinnerPlayerId;
      byte tiedPlayersMask = EmptyMask;
      byte tiedPlayerCount = ZeroTiedPlayerCount;

      for(byte playerId = ProximityGameState.Player1Id ; playerId <= effectivePlayerCount ; playerId += PlayerIdIncrement)
      {
        ushort score = state.GetScore(playerId);
        byte playerBit = (byte)(BitShiftBase << (playerId - PlayerIdIndexOffset));

        if(tiedPlayerCount == ZeroTiedPlayerCount || score > highestScore)
        {
          highestScore = score;
          candidateWinnerId = playerId;
          tiedPlayersMask = playerBit;
          tiedPlayerCount = SingleTiedPlayerCount;
        }
        else if(score == highestScore)
        {
          tiedPlayersMask = (byte)(tiedPlayersMask | playerBit);
          tiedPlayerCount += SingleTiedPlayerCount;
        }
      }

      bool isDraw = tiedPlayerCount > SingleTiedPlayerCount;
      byte resolvedWinnerId = isDraw ? MatchOutcome.NoWinnerPlayerId : candidateWinnerId;

      return new(MatchPhase.Completed , resolvedWinnerId , highestScore , isDraw , tiedPlayersMask , tiedPlayerCount);
    }
  }
}