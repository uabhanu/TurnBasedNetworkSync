namespace Tests.Editor.AI
{
  using NUnit.Framework;
  using Runtime.AI;
  using Runtime.Commands;
  using Runtime.Simulation;
  using Runtime.State;
  using System;

  [TestFixture]
  public sealed class ProximityBotEvaluatorTests
  {
    private const byte AdjacentOffset = 1;
    private const byte CellBottomLeftCorner = 84;
    private const byte CellBottomRightCorner = 95;
    private const byte CellCenterBottomLeft = 53;
    private const byte CellCenterBottomRight = 54;
    private const byte CellCenterTopLeft = 41;
    private const byte CellCenterTopRight = 42;
    private const byte CellDoubleCaptureJunction = 27;
    private const byte CellEnemyHigh = 40;
    private const byte CellEnemyLow = 10;
    private const byte CellEnemyPairFirst = 14;
    private const byte CellEnemyPairSecond = 40;
    private const byte CellFriendlyAnchor = 70;
    private const byte CellHoleSurrounded = 28;
    private const byte CellNearEnemyHigh = 41;
    private const byte CellNearEnemyLow = 9;
    private const byte CellNearFriendly = 71;
    private const byte CellSingleHighTarget = 10;
    private const byte CellTopLeftCorner = 0;
    private const byte CellTopRightCorner = 11;
    private const uint CommandIdOne = 1u;
    private const byte EnemyHighValue = 14;
    private const byte EnemyLowValue = 4;
    private const byte FriendlyAnchorValue = 10;
    private const byte HighActiveTile = 19;
    private const byte LowActiveTile = 2;
    private const byte MidActiveTile = 16;
    private const byte PairEnemyValue = 9;
    private const byte SixteenHoles = 16;
    private const uint TestSeed = 9001u;
    private const byte TwoPlayers = 2;
    private const long ZeroAllocatedBytes = 0L;

    [Test]
    public void TrySelectBestMove_PrefersHighValueCaptureOverLowCaptureAndBuff_WithZeroHeapAllocations()
    {
      WarmUpEvaluatorHotPaths();

      ProximityGameState state = CreateCleanState(MidActiveTile);
      state.Owners[CellEnemyLow] = ProximityGameState.Player2Id;
      state.Values[CellEnemyLow] = EnemyLowValue;
      state.Owners[CellEnemyHigh] = ProximityGameState.Player2Id;
      state.Values[CellEnemyHigh] = EnemyHighValue;
      state.Owners[CellFriendlyAnchor] = ProximityGameState.Player1Id;
      state.Values[CellFriendlyAnchor] = FriendlyAnchorValue;

      long allocatedBefore = GC.GetAllocatedBytesForCurrentThread();

      int highCaptureScore = ProximityBotEvaluator.EvaluateCell(in state , ProximityGameState.Player1Id , CellNearEnemyHigh , MidActiveTile);
      int lowCaptureScore = ProximityBotEvaluator.EvaluateCell(in state , ProximityGameState.Player1Id , CellNearEnemyLow , MidActiveTile);
      int buffScore = ProximityBotEvaluator.EvaluateCell(in state , ProximityGameState.Player1Id , CellNearFriendly , MidActiveTile);
      bool foundMove = ProximityBotEvaluator.TrySelectBestMove(in state , out byte chosenCell);

      long allocatedBytes = GC.GetAllocatedBytesForCurrentThread() - allocatedBefore;

      Assert.That(allocatedBytes , Is.EqualTo(ZeroAllocatedBytes));
      Assert.That(foundMove , Is.True);
      Assert.That(highCaptureScore , Is.GreaterThan(lowCaptureScore));
      Assert.That(lowCaptureScore , Is.GreaterThan(buffScore));
      Assert.That(ProximityBotEvaluator.EvaluateCell(in state , ProximityGameState.Player1Id , chosenCell , MidActiveTile) , Is.EqualTo(highCaptureScore));
    }

    [Test]
    public void TrySelectBestMove_PrefersDoubleCaptureOverHigherSingleCapture()
    {
      ProximityGameState state = CreateCleanState(MidActiveTile);
      state.Owners[CellEnemyPairFirst] = ProximityGameState.Player2Id;
      state.Values[CellEnemyPairFirst] = PairEnemyValue;
      state.Owners[CellEnemyPairSecond] = ProximityGameState.Player2Id;
      state.Values[CellEnemyPairSecond] = PairEnemyValue;
      state.Owners[CellSingleHighTarget] = ProximityGameState.Player2Id;
      state.Values[CellSingleHighTarget] = EnemyHighValue;

      bool foundMove = ProximityBotEvaluator.TrySelectBestMove(in state , out byte chosenCell);

      Assert.That(foundMove , Is.True);
      Assert.That(chosenCell , Is.EqualTo(CellDoubleCaptureJunction));
    }

    [Test]
    public void EvaluateCell_PrefersFriendlyBuffOverIsolatedEmptyCell()
    {
      ProximityGameState state = CreateCleanState(LowActiveTile);
      state.Owners[CellFriendlyAnchor] = ProximityGameState.Player1Id;
      state.Values[CellFriendlyAnchor] = FriendlyAnchorValue;

      int buffCellScore = ProximityBotEvaluator.EvaluateCell(in state , ProximityGameState.Player1Id , CellNearFriendly , LowActiveTile);
      int isolatedCellScore = ProximityBotEvaluator.EvaluateCell(in state , ProximityGameState.Player1Id , CellCenterTopLeft , LowActiveTile);

      Assert.That(buffCellScore , Is.GreaterThan(isolatedCellScore));
    }

    [Test]
    public void EvaluateCell_BlockedHoleAndOccupiedCells_ReturnInvalidScoreAndAreNeverSelected()
    {
      ProximityGameState state = CreateCleanState(HighActiveTile);

      // Surround a hole cell with high-value enemies so it would look lucrative if holes weren't blocked
      state.Owners[CellHoleSurrounded] = ProximityGameState.HoleOwner;
      state.Owners[CellHoleSurrounded - AdjacentOffset] = ProximityGameState.Player2Id;
      state.Values[CellHoleSurrounded - AdjacentOffset] = EnemyHighValue;
      state.Owners[CellHoleSurrounded + AdjacentOffset] = ProximityGameState.Player2Id;
      state.Values[CellHoleSurrounded + AdjacentOffset] = EnemyHighValue;

      int holeScore = ProximityBotEvaluator.EvaluateCell(in state , ProximityGameState.Player1Id , CellHoleSurrounded , HighActiveTile);
      int occupiedScore = ProximityBotEvaluator.EvaluateCell(in state , ProximityGameState.Player1Id , (byte)(CellHoleSurrounded - AdjacentOffset) , HighActiveTile);
      bool foundMove = ProximityBotEvaluator.TrySelectBestMove(in state , out byte chosenCell);

      Assert.That(holeScore , Is.EqualTo(ProximityBotEvaluator.InvalidCellScore));
      Assert.That(occupiedScore , Is.EqualTo(ProximityBotEvaluator.InvalidCellScore));
      Assert.That(foundMove , Is.True);
      Assert.That(chosenCell , Is.Not.EqualTo(CellHoleSurrounded));
      Assert.That(state.Owners[chosenCell] , Is.EqualTo(ProximityGameState.EmptyOwner));
    }

    [Test]
    public void TrySelectBestMove_HighTilePrefersCentralControl_LowTilePrefersShelteredCorner()
    {
      ProximityGameState highTileState = CreateCleanState(HighActiveTile);
      bool foundHighMove = ProximityBotEvaluator.TrySelectBestMove(in highTileState , out byte highCell);

      Assert.That(foundHighMove , Is.True);
      Assert.That(highCell , Is.EqualTo(CellCenterTopLeft).Or.EqualTo(CellCenterTopRight).Or.EqualTo(CellCenterBottomLeft).Or.EqualTo(CellCenterBottomRight));

      ProximityGameState lowTileState = CreateCleanState(LowActiveTile);
      bool foundLowMove = ProximityBotEvaluator.TrySelectBestMove(in lowTileState , out byte lowCell);

      Assert.That(foundLowMove , Is.True);
      Assert.That(lowCell , Is.EqualTo(CellTopLeftCorner).Or.EqualTo(CellTopRightCorner).Or.EqualTo(CellBottomLeftCorner).Or.EqualTo(CellBottomRightCorner));
    }

    [Test]
    public void TrySelectBestMove_WithBoardHoles_IsDeterministicAcrossPeers_WithZeroHeapAllocations()
    {
      WarmUpEvaluatorHotPaths();

      MatchRulesConfig rules = MatchRulesConfig.Create(randomTurns : false , enableHoles : true , SixteenHoles , SixteenHoles);
      ProximityRollbackReconciler peerA = new();
      ProximityRollbackReconciler peerB = new();
      peerA.Initialise(TestSeed , TwoPlayers , ProximityGameState.UnlimitedTileBudget , rules);
      peerB.Initialise(TestSeed , TwoPlayers , ProximityGameState.UnlimitedTileBudget , rules);

      ProximityGameState stateA = peerA.CurrentState;
      ProximityGameState stateB = peerB.CurrentState;

      long allocatedBefore = GC.GetAllocatedBytesForCurrentThread();

      bool foundA = ProximityBotEvaluator.TrySelectBestMove(in stateA , out byte cellA);
      bool foundB = ProximityBotEvaluator.TrySelectBestMove(in stateB , out byte cellB);

      long allocatedBytes = GC.GetAllocatedBytesForCurrentThread() - allocatedBefore;

      Assert.That(allocatedBytes , Is.EqualTo(ZeroAllocatedBytes));
      Assert.That(foundA && foundB , Is.True);
      Assert.That(cellA , Is.EqualTo(cellB));
      Assert.That(stateA.Owners[cellA] , Is.EqualTo(ProximityGameState.EmptyOwner));
    }

    [Test]
    public void TryBuildMoveCommand_BuildsValidExecutableCommandAndRejectsCompletedMatch()
    {
      ProximityRollbackReconciler reconciler = new();
      reconciler.Initialise(TestSeed , TwoPlayers);
      ProximityGameState activeState = reconciler.CurrentState;

      bool built = ProximityBotEvaluator.TryBuildMoveCommand(in activeState , CommandIdOne , out PlaceTileCommand command);
      Assert.That(built , Is.True);
      Assert.That(ProximityRuleset.ValidateMove(in activeState , in command) , Is.EqualTo(MoveValidationResult.Valid));

      MoveValidationResult result = command.Execute(ref activeState);
      Assert.That(result , Is.EqualTo(MoveValidationResult.Valid));

      activeState.CompleteMatch();
      bool builtAfterComplete = ProximityBotEvaluator.TryBuildMoveCommand(in activeState , CommandIdOne , out _);
      Assert.That(builtAfterComplete , Is.False);
    }

    private static ProximityGameState CreateCleanState(byte nextTileValue) { return new() { PlayerCount = TwoPlayers , ActivePlayerId = ProximityGameState.Player1Id , NextTileValue = nextTileValue , MatchPhase = MatchPhase.Playing , TileDealer = new(TestSeed) }; }

    private static void WarmUpEvaluatorHotPaths()
    {
      ProximityGameState state = CreateCleanState(MidActiveTile);
      state.Owners[CellEnemyHigh] = ProximityGameState.Player2Id;
      state.Values[CellEnemyHigh] = EnemyHighValue;
      _ = ProximityBotEvaluator.EvaluateCell(in state , ProximityGameState.Player1Id , CellNearEnemyHigh , MidActiveTile);
      _ = ProximityBotEvaluator.TrySelectBestMove(in state , out _);
      _ = ProximityBotEvaluator.TryBuildMoveCommand(in state , CommandIdOne , out _);
    }
  }
}