namespace Tests.Editor.Simulation
{
  using NUnit.Framework;
  using Runtime.Commands;
  using Runtime.Simulation;
  using Runtime.State;
  using System;

  [TestFixture]
  public sealed class ProximityRulesetTests
  {
    private const byte BudgetFourTiles = 4;
    private const byte BudgetThreeTiles = 3;
    private const byte BudgetTwoTiles = 2;
    private const byte CellForty = 40;
    private const byte CellNineteen = 19;
    private const byte CellOne = 1;
    private const byte CellSixty = 60;
    private const byte CellTwenty = 20;
    private const byte CellZero = 0;
    private const uint CommandIdFour = 4u;
    private const uint CommandIdOne = 1u;
    private const uint CommandIdThree = 3u;
    private const uint CommandIdTwo = 2u;
    private const uint CommandIdZero = 0u;
    private const byte ExpectedCompletedCells = 96;
    private const uint ExpectedOneRollback = 1u;
    private const byte ExpectedOneTiedPlayer = 1;
    private const byte ExpectedPenultimateCells = 95;
    private const byte ExpectedThreeTiedPlayers = 3;
    private const byte ExpectedTwoTiedPlayers = 2;
    private const ushort ExpectedWinningScoreEighteen = 18;
    private const ushort ExpectedWinningScoreFifteen = 15;
    private const ushort ExpectedWinningScoreTwelve = 12;
    private const ushort ExpectedWinningScoreTwenty = 20;
    private const byte ExpectedZeroTiedPlayers = 0;
    private const byte FirstCellOffset = 1;
    private const byte InvalidPlayerZero = 0;
    private const byte InvalidTileHigh = 21;
    private const byte InvalidTileZero = 0;
    private const int LastCellIndex = ProximityGameState.TotalCells - 1;
    private const byte OutOfBoundsCell = 96;
    private const byte PlayerIdIndexOffset = 1;
    private const int StartCellIndex = 0;
    private const uint TestSeed = 1337u;
    private const byte ThreePlayers = 3;
    private const uint TickFour = 4u;
    private const uint TickOne = 1u;
    private const uint TickThree = 3u;
    private const uint TickTwo = 2u;
    private const uint TickZero = 0u;
    private const byte TileValueEighteen = 18;
    private const byte TileValueFifteen = 15;
    private const byte TileValueFive = 5;
    private const byte TileValueOne = 1;
    private const byte TileValueTen = 10;
    private const byte TileValueTwelve = 12;
    private const byte TileValueTwenty = 20;
    private const long ZeroAllocatedBytes = 0L;

    [Test]
    public void ValidateMove_ChecksAllRulesetContracts_WithZeroHeapAllocations()
    {
      WarmUpJitPaths();

      ProximityGameState state = new() { SimulationTick = TickZero , PlayerCount = ProximityGameState.MinPlayerCount , ActivePlayerId = ProximityGameState.Player1Id , MatchPhase = MatchPhase.Playing };
      state.Owners[CellOne] = ProximityGameState.Player2Id;
      state.Values[CellOne] = TileValueFive;

      PlaceTileCommand validCmd = new() { CommandId = CommandIdOne , TargetTick = TickZero , PlayerId = ProximityGameState.Player1Id , CellIndex = CellZero , TileValue = TileValueTen };
      PlaceTileCommand invalidPlayerCmd = new() { CommandId = CommandIdOne , TargetTick = TickZero , PlayerId = InvalidPlayerZero , CellIndex = CellZero , TileValue = TileValueTen };
      PlaceTileCommand inactiveSeatCmd = new() { CommandId = CommandIdOne , TargetTick = TickZero , PlayerId = ProximityGameState.Player3Id , CellIndex = CellZero , TileValue = TileValueTen };
      PlaceTileCommand wrongTurnCmd = new() { CommandId = CommandIdOne , TargetTick = TickZero , PlayerId = ProximityGameState.Player2Id , CellIndex = CellZero , TileValue = TileValueTen };
      PlaceTileCommand outOfBoundsCmd = new() { CommandId = CommandIdOne , TargetTick = TickZero , PlayerId = ProximityGameState.Player1Id , CellIndex = OutOfBoundsCell , TileValue = TileValueTen };
      PlaceTileCommand tileTooLowCmd = new() { CommandId = CommandIdOne , TargetTick = TickZero , PlayerId = ProximityGameState.Player1Id , CellIndex = CellZero , TileValue = InvalidTileZero };
      PlaceTileCommand tileTooHighCmd = new() { CommandId = CommandIdOne , TargetTick = TickZero , PlayerId = ProximityGameState.Player1Id , CellIndex = CellZero , TileValue = InvalidTileHigh };
      PlaceTileCommand occupiedCellCmd = new() { CommandId = CommandIdOne , TargetTick = TickZero , PlayerId = ProximityGameState.Player1Id , CellIndex = CellOne , TileValue = TileValueTen };

      ProximityGameState completedState = state;
      completedState.CompleteMatch();

      long allocatedBefore = GC.GetAllocatedBytesForCurrentThread();

      MoveValidationResult validResult = ProximityRuleset.ValidateMove(in state , in validCmd);
      MoveValidationResult invalidPlayerResult = ProximityRuleset.ValidateMove(in state , in invalidPlayerCmd);
      MoveValidationResult inactiveSeatResult = ProximityRuleset.ValidateMove(in state , in inactiveSeatCmd);
      MoveValidationResult wrongTurnResult = ProximityRuleset.ValidateMove(in state , in wrongTurnCmd);
      MoveValidationResult outOfBoundsResult = ProximityRuleset.ValidateMove(in state , in outOfBoundsCmd);
      MoveValidationResult tileTooLowResult = ProximityRuleset.ValidateMove(in state , in tileTooLowCmd);
      MoveValidationResult tileTooHighResult = ProximityRuleset.ValidateMove(in state , in tileTooHighCmd);
      MoveValidationResult occupiedResult = ProximityRuleset.ValidateMove(in state , in occupiedCellCmd);
      MoveValidationResult completedResult = ProximityRuleset.ValidateMove(in completedState , in validCmd);

      long allocatedBytes = GC.GetAllocatedBytesForCurrentThread() - allocatedBefore;

      Assert.That(allocatedBytes , Is.EqualTo(ZeroAllocatedBytes));
      Assert.That(validResult , Is.EqualTo(MoveValidationResult.Valid));
      Assert.That(invalidPlayerResult , Is.EqualTo(MoveValidationResult.InvalidPlayer));
      Assert.That(inactiveSeatResult , Is.EqualTo(MoveValidationResult.InvalidPlayer));
      Assert.That(wrongTurnResult , Is.EqualTo(MoveValidationResult.WrongTurn));
      Assert.That(outOfBoundsResult , Is.EqualTo(MoveValidationResult.CellOutOfBounds));
      Assert.That(tileTooLowResult , Is.EqualTo(MoveValidationResult.InvalidTileValue));
      Assert.That(tileTooHighResult , Is.EqualTo(MoveValidationResult.InvalidTileValue));
      Assert.That(occupiedResult , Is.EqualTo(MoveValidationResult.CellOccupied));
      Assert.That(completedResult , Is.EqualTo(MoveValidationResult.MatchCompleted));
    }

    [Test]
    public void PlaceTileCommand_RejectsWrongTurnMove_WithoutMutatingState()
    {
      ProximityGameState state = new() { SimulationTick = TickZero , PlayerCount = ProximityGameState.MinPlayerCount , ActivePlayerId = ProximityGameState.Player1Id , MatchPhase = MatchPhase.Playing , TileDealer = new(TestSeed) };
      state.DrawNextTile();
      ProximityGameState initialState = state;

      PlaceTileCommand wrongTurnCommand = new() { CommandId = CommandIdOne , TargetTick = TickZero , PlayerId = ProximityGameState.Player2Id , CellIndex = CellZero , TileValue = TileValueTen };
      MoveValidationResult result = wrongTurnCommand.Execute(ref state);

      Assert.That(result , Is.EqualTo(MoveValidationResult.WrongTurn));
      Assert.That(state.Equals(initialState) , Is.True);
    }

    [Test]
    public void FullBoardFill_TransitionsToCompletedAndBlocksFurtherMoves_WithZeroHeapAllocations()
    {
      WarmUpJitPaths();

      ProximityGameState state = new() { SimulationTick = TickZero , PlayerCount = ProximityGameState.MaxPlayerCount , ActivePlayerId = ProximityGameState.Player1Id , MatchPhase = MatchPhase.Playing , TileDealer = new(TestSeed) };
      state.DrawNextTile();

      long allocatedBefore = GC.GetAllocatedBytesForCurrentThread();

      for(int cellIndex = StartCellIndex ; cellIndex < LastCellIndex ; cellIndex++)
      {
        byte playerId = (byte)((cellIndex % ProximityGameState.MaxPlayerCount) + PlayerIdIndexOffset);
        PlaceTileCommand move = new() { CommandId = (uint)(cellIndex + FirstCellOffset) , TargetTick = (uint)cellIndex , PlayerId = playerId , CellIndex = (byte)cellIndex , TileValue = TileValueOne };
        MoveValidationResult stepResult = move.Execute(ref state);

        Assert.That(stepResult , Is.EqualTo(MoveValidationResult.Valid));
      }

      MatchPhase phaseBeforeFinalCell = state.MatchPhase;
      byte occupiedBeforeFinalCell = state.OccupiedCellCount;

      byte finalPlayerId = (byte)((LastCellIndex % ProximityGameState.MaxPlayerCount) + PlayerIdIndexOffset);
      PlaceTileCommand finalMove = new() { CommandId = (uint)(LastCellIndex + FirstCellOffset) , TargetTick = (uint)LastCellIndex , PlayerId = finalPlayerId , CellIndex = (byte)LastCellIndex , TileValue = TileValueOne };
      MoveValidationResult finalResult = finalMove.Execute(ref state);

      PlaceTileCommand postMatchMove = new() { CommandId = (uint)(ProximityGameState.TotalCells + FirstCellOffset) , TargetTick = (uint)ProximityGameState.TotalCells , PlayerId = ProximityGameState.Player1Id , CellIndex = CellZero , TileValue = TileValueOne };
      MoveValidationResult postMatchResult = postMatchMove.Execute(ref state);

      MatchOutcome outcome = ProximityRuleset.EvaluateMatchOutcome(in state);
      long allocatedBytes = GC.GetAllocatedBytesForCurrentThread() - allocatedBefore;

      Assert.That(allocatedBytes , Is.EqualTo(ZeroAllocatedBytes));
      Assert.That(phaseBeforeFinalCell , Is.EqualTo(MatchPhase.Playing));
      Assert.That(occupiedBeforeFinalCell , Is.EqualTo(ExpectedPenultimateCells));
      Assert.That(finalResult , Is.EqualTo(MoveValidationResult.Valid));
      Assert.That(state.MatchPhase , Is.EqualTo(MatchPhase.Completed));
      Assert.That(state.OccupiedCellCount , Is.EqualTo(ExpectedCompletedCells));
      Assert.That(state.NextTileValue , Is.EqualTo(ProximityGameState.NoTileValue));
      Assert.That(postMatchResult , Is.EqualTo(MoveValidationResult.MatchCompleted));
      Assert.That(outcome.IsCompleted , Is.True);
    }

    [Test]
    public void TileBudgetExhaustion_TransitionsToCompletedAndResolvesThreePlayerWinner()
    {
      ProximityRollbackReconciler reconciler = new();
      reconciler.Initialise(TestSeed , ThreePlayers , BudgetThreeTiles);

      PlaceTileCommand moveOne = new() { CommandId = CommandIdOne , TargetTick = TickZero , PlayerId = ProximityGameState.Player1Id , CellIndex = CellZero , TileValue = TileValueFive };
      PlaceTileCommand moveTwo = new() { CommandId = CommandIdTwo , TargetTick = TickOne , PlayerId = ProximityGameState.Player2Id , CellIndex = CellTwenty , TileValue = TileValueTen };
      PlaceTileCommand moveThree = new() { CommandId = CommandIdThree , TargetTick = TickTwo , PlayerId = ProximityGameState.Player3Id , CellIndex = CellForty , TileValue = TileValueEighteen };
      PlaceTileCommand blockedPostMatchMove = new() { CommandId = CommandIdFour , TargetTick = TickThree , PlayerId = ProximityGameState.Player1Id , CellIndex = CellSixty , TileValue = TileValueTwenty };

      reconciler.TrySubmitCommand(in moveOne , out _);
      reconciler.TrySubmitCommand(in moveTwo , out _);

      MatchOutcome midMatchOutcome = reconciler.CurrentMatchOutcome;
      Assert.That(midMatchOutcome.IsCompleted , Is.False);
      Assert.That(midMatchOutcome.HasWinner , Is.False);
      Assert.That(midMatchOutcome.WinnerPlayerId , Is.EqualTo(MatchOutcome.NoWinnerPlayerId));
      Assert.That(midMatchOutcome.TiedPlayerCount , Is.EqualTo(ExpectedZeroTiedPlayers));

      reconciler.TrySubmitCommand(in moveThree , out _);
      bool postMatchAccepted = reconciler.TrySubmitCommand(in blockedPostMatchMove , out _);

      MatchOutcome finalOutcome = reconciler.CurrentMatchOutcome;
      Assert.That(postMatchAccepted , Is.False);
      Assert.That(reconciler.CurrentState.MatchPhase , Is.EqualTo(MatchPhase.Completed));
      Assert.That(finalOutcome.IsCompleted , Is.True);
      Assert.That(finalOutcome.HasWinner , Is.True);
      Assert.That(finalOutcome.IsDraw , Is.False);
      Assert.That(finalOutcome.WinnerPlayerId , Is.EqualTo(ProximityGameState.Player3Id));
      Assert.That(finalOutcome.WinningScore , Is.EqualTo(ExpectedWinningScoreEighteen));
      Assert.That(finalOutcome.TiedPlayerCount , Is.EqualTo(ExpectedOneTiedPlayer));
    }

    [Test]
    public void EvaluateMatchOutcome_ResolvesMultiPlayerDrawsAndLowerPlaceTies()
    {
      // 1. Two-way draw for 1st in a 4-player match (P1 & P3 tied at 20; P2 & P4 at 10)
      ProximityRollbackReconciler twoWayDrawReconciler = new();
      twoWayDrawReconciler.Initialise(TestSeed , ProximityGameState.MaxPlayerCount , BudgetFourTiles);

      PlaceTileCommand drawMoveOne = new() { CommandId = CommandIdOne , TargetTick = TickZero , PlayerId = ProximityGameState.Player1Id , CellIndex = CellZero , TileValue = TileValueTwenty };
      PlaceTileCommand drawMoveTwo = new() { CommandId = CommandIdTwo , TargetTick = TickOne , PlayerId = ProximityGameState.Player2Id , CellIndex = CellTwenty , TileValue = TileValueTen };
      PlaceTileCommand drawMoveThree = new() { CommandId = CommandIdThree , TargetTick = TickTwo , PlayerId = ProximityGameState.Player3Id , CellIndex = CellForty , TileValue = TileValueTwenty };
      PlaceTileCommand drawMoveFour = new() { CommandId = CommandIdFour , TargetTick = TickThree , PlayerId = ProximityGameState.Player4Id , CellIndex = CellSixty , TileValue = TileValueTen };

      twoWayDrawReconciler.TrySubmitCommand(in drawMoveOne , out _);
      twoWayDrawReconciler.TrySubmitCommand(in drawMoveTwo , out _);
      twoWayDrawReconciler.TrySubmitCommand(in drawMoveThree , out _);
      twoWayDrawReconciler.TrySubmitCommand(in drawMoveFour , out _);

      MatchOutcome twoWayDrawOutcome = twoWayDrawReconciler.CurrentMatchOutcome;
      Assert.That(twoWayDrawOutcome.IsCompleted , Is.True);
      Assert.That(twoWayDrawOutcome.IsDraw , Is.True);
      Assert.That(twoWayDrawOutcome.HasWinner , Is.False);
      Assert.That(twoWayDrawOutcome.WinnerPlayerId , Is.EqualTo(MatchOutcome.NoWinnerPlayerId));
      Assert.That(twoWayDrawOutcome.WinningScore , Is.EqualTo(ExpectedWinningScoreTwenty));
      Assert.That(twoWayDrawOutcome.TiedPlayerCount , Is.EqualTo(ExpectedTwoTiedPlayers));
      Assert.That(twoWayDrawOutcome.IsPlayerTiedForFirst(ProximityGameState.Player1Id) , Is.True);
      Assert.That(twoWayDrawOutcome.IsPlayerTiedForFirst(ProximityGameState.Player2Id) , Is.False);
      Assert.That(twoWayDrawOutcome.IsPlayerTiedForFirst(ProximityGameState.Player3Id) , Is.True);
      Assert.That(twoWayDrawOutcome.IsPlayerTiedForFirst(ProximityGameState.Player4Id) , Is.False);

      // 2. Three-way draw in a 3-player match (all at 12)
      ProximityRollbackReconciler threeWayDrawReconciler = new();
      threeWayDrawReconciler.Initialise(TestSeed , ThreePlayers , BudgetThreeTiles);

      PlaceTileCommand tieMoveOne = new() { CommandId = CommandIdOne , TargetTick = TickZero , PlayerId = ProximityGameState.Player1Id , CellIndex = CellZero , TileValue = TileValueTwelve };
      PlaceTileCommand tieMoveTwo = new() { CommandId = CommandIdTwo , TargetTick = TickOne , PlayerId = ProximityGameState.Player2Id , CellIndex = CellTwenty , TileValue = TileValueTwelve };
      PlaceTileCommand tieMoveThree = new() { CommandId = CommandIdThree , TargetTick = TickTwo , PlayerId = ProximityGameState.Player3Id , CellIndex = CellForty , TileValue = TileValueTwelve };

      threeWayDrawReconciler.TrySubmitCommand(in tieMoveOne , out _);
      threeWayDrawReconciler.TrySubmitCommand(in tieMoveTwo , out _);
      threeWayDrawReconciler.TrySubmitCommand(in tieMoveThree , out _);

      MatchOutcome threeWayDrawOutcome = threeWayDrawReconciler.CurrentMatchOutcome;
      Assert.That(threeWayDrawOutcome.IsDraw , Is.True);
      Assert.That(threeWayDrawOutcome.WinningScore , Is.EqualTo(ExpectedWinningScoreTwelve));
      Assert.That(threeWayDrawOutcome.TiedPlayerCount , Is.EqualTo(ExpectedThreeTiedPlayers));
      Assert.That(threeWayDrawOutcome.IsPlayerTiedForFirst(ProximityGameState.Player1Id) , Is.True);
      Assert.That(threeWayDrawOutcome.IsPlayerTiedForFirst(ProximityGameState.Player2Id) , Is.True);
      Assert.That(threeWayDrawOutcome.IsPlayerTiedForFirst(ProximityGameState.Player3Id) , Is.True);

      // 3. Outright winner when 2nd/3rd/4th places tie (P2=20; P1, P3, P4=10)
      ProximityRollbackReconciler clearWinnerReconciler = new();
      clearWinnerReconciler.Initialise(TestSeed , ProximityGameState.MaxPlayerCount , BudgetFourTiles);

      PlaceTileCommand winMoveOne = new() { CommandId = CommandIdOne , TargetTick = TickZero , PlayerId = ProximityGameState.Player1Id , CellIndex = CellZero , TileValue = TileValueTen };
      PlaceTileCommand winMoveTwo = new() { CommandId = CommandIdTwo , TargetTick = TickOne , PlayerId = ProximityGameState.Player2Id , CellIndex = CellTwenty , TileValue = TileValueTwenty };
      PlaceTileCommand winMoveThree = new() { CommandId = CommandIdThree , TargetTick = TickTwo , PlayerId = ProximityGameState.Player3Id , CellIndex = CellForty , TileValue = TileValueTen };
      PlaceTileCommand winMoveFour = new() { CommandId = CommandIdFour , TargetTick = TickThree , PlayerId = ProximityGameState.Player4Id , CellIndex = CellSixty , TileValue = TileValueTen };

      clearWinnerReconciler.TrySubmitCommand(in winMoveOne , out _);
      clearWinnerReconciler.TrySubmitCommand(in winMoveTwo , out _);
      clearWinnerReconciler.TrySubmitCommand(in winMoveThree , out _);
      clearWinnerReconciler.TrySubmitCommand(in winMoveFour , out _);

      MatchOutcome clearWinnerOutcome = clearWinnerReconciler.CurrentMatchOutcome;
      Assert.That(clearWinnerOutcome.IsCompleted , Is.True);
      Assert.That(clearWinnerOutcome.IsDraw , Is.False);
      Assert.That(clearWinnerOutcome.HasWinner , Is.True);
      Assert.That(clearWinnerOutcome.WinnerPlayerId , Is.EqualTo(ProximityGameState.Player2Id));
      Assert.That(clearWinnerOutcome.WinningScore , Is.EqualTo(ExpectedWinningScoreTwenty));
      Assert.That(clearWinnerOutcome.TiedPlayerCount , Is.EqualTo(ExpectedOneTiedPlayer));
    }

    [Test]
    public void LateCommandAfterSpeculativeCompletion_RollsBackAndRecomputesWinner_WithZeroHeapAllocations()
    {
      WarmUpJitPaths();

      ProximityRollbackReconciler reconciler = new();
      reconciler.Initialise(TestSeed , ProximityGameState.MinPlayerCount , BudgetTwoTiles);

      PlaceTileCommand speculativeMoveOne = new() { CommandId = CommandIdOne , TargetTick = TickZero , PlayerId = ProximityGameState.Player1Id , CellIndex = CellZero , TileValue = TileValueTen };
      PlaceTileCommand speculativeMoveTwo = new() { CommandId = CommandIdTwo , TargetTick = TickOne , PlayerId = ProximityGameState.Player2Id , CellIndex = CellTwenty , TileValue = TileValueFifteen };
      PlaceTileCommand lateSupersedingMove = new() { CommandId = CommandIdZero , TargetTick = TickZero , PlayerId = ProximityGameState.Player1Id , CellIndex = CellNineteen , TileValue = TileValueTwenty };

      reconciler.TrySubmitCommand(in speculativeMoveOne , out _);
      reconciler.TrySubmitCommand(in speculativeMoveTwo , out _);

      MatchOutcome speculativeOutcome = reconciler.CurrentMatchOutcome;
      Assert.That(speculativeOutcome.WinnerPlayerId , Is.EqualTo(ProximityGameState.Player2Id));
      Assert.That(speculativeOutcome.WinningScore , Is.EqualTo(ExpectedWinningScoreFifteen));

      long allocatedBefore = GC.GetAllocatedBytesForCurrentThread();
      bool accepted = reconciler.TrySubmitCommand(in lateSupersedingMove , out bool didRollback);
      MatchOutcome reconciledOutcome = reconciler.CurrentMatchOutcome;
      long allocatedBytes = GC.GetAllocatedBytesForCurrentThread() - allocatedBefore;

      Assert.That(allocatedBytes , Is.EqualTo(ZeroAllocatedBytes));
      Assert.That(accepted , Is.True);
      Assert.That(didRollback , Is.True);
      Assert.That(reconciler.RollbackCount , Is.EqualTo(ExpectedOneRollback));
      Assert.That(reconciler.CurrentState.MatchPhase , Is.EqualTo(MatchPhase.Completed));
      Assert.That(reconciledOutcome.HasWinner , Is.True);
      Assert.That(reconciledOutcome.WinnerPlayerId , Is.EqualTo(ProximityGameState.Player1Id));
      Assert.That(reconciledOutcome.WinningScore , Is.EqualTo(ExpectedWinningScoreTwenty));
    }

    private static void WarmUpJitPaths()
    {
      ProximityRollbackReconciler warmUp = new();
      warmUp.Initialise(TestSeed , ProximityGameState.MinPlayerCount , BudgetTwoTiles);

      PlaceTileCommand first = new() { CommandId = CommandIdOne , TargetTick = TickZero , PlayerId = ProximityGameState.Player1Id , CellIndex = CellZero , TileValue = TileValueTen };
      PlaceTileCommand second = new() { CommandId = CommandIdTwo , TargetTick = TickOne , PlayerId = ProximityGameState.Player2Id , CellIndex = CellTwenty , TileValue = TileValueFifteen };
      PlaceTileCommand late = new() { CommandId = CommandIdZero , TargetTick = TickZero , PlayerId = ProximityGameState.Player1Id , CellIndex = CellNineteen , TileValue = TileValueTwenty };

      warmUp.TrySubmitCommand(in first , out _);
      warmUp.TrySubmitCommand(in second , out _);
      warmUp.TrySubmitCommand(in late , out _);
      _ = warmUp.CurrentMatchOutcome;

      ProximityGameState state = warmUp.CurrentState;
      _ = ProximityRuleset.ValidateMove(in state , in first);
      _ = ProximityRuleset.EvaluateMatchOutcome(in state);
    }
  }
}