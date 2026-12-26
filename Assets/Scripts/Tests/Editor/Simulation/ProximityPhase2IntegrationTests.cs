namespace Tests.Editor.Simulation
{
  using NUnit.Framework;
  using Runtime.Commands;
  using Runtime.Simulation;
  using Runtime.State;
  using System;

  [TestFixture]
  public sealed class ProximityPhase2IntegrationTests
  {
    private const byte BudgetEightTiles = 8;
    private const byte CellFifteen = 15;
    private const byte CellFourteen = 14;
    private const byte CellOne = 1;
    private const byte CellThirteen = 13;
    private const byte CellThree = 3;
    private const byte CellTwelve = 12;
    private const byte CellTwo = 2;
    private const byte CellZero = 0;
    private const uint CommandIdEight = 8u;
    private const uint CommandIdFive = 5u;
    private const uint CommandIdFour = 4u;
    private const uint CommandIdOne = 1u;
    private const uint CommandIdSeven = 7u;
    private const uint CommandIdSix = 6u;
    private const uint CommandIdThree = 3u;
    private const uint CommandIdTwo = 2u;
    private const byte DrawCellStride = 20;
    private const byte DrawTileValue = 12;
    private const byte FirstCellOffset = 1;
    private const int FullMatchCommandLogCapacity = 128;
    private const int FullMatchSnapshotCapacity = 96;
    private const byte PlayerIdIndexOffset = 1;
    private const int StartIndex = 0;
    private const uint TestSeed = 1337u;
    private const byte ThreePlayers = 3;
    private const uint TickEight = 8u;
    private const uint TickFour = 4u;
    private const uint TickOne = 1u;
    private const uint TickZero = 0u;
    private const byte TileValueEight = 8;
    private const byte TileValueEighteen = 18;
    private const byte TileValueFourteen = 14;
    private const byte TileValueSix = 6;
    private const byte TileValueSixteen = 16;
    private const byte TileValueTen = 10;
    private const byte TileValueTwelve = 12;
    private const byte TileValueTwenty = 20;
    private const long ZeroAllocatedBytes = 0L;

    [TestCase(ProximityGameState.MinPlayerCount)]
    [TestCase(ThreePlayers)]
    [TestCase(ProximityGameState.MaxPlayerCount)]
    public void FullBoardMatch_CyclesTurnsCompletesAtCell96AndBlocksPostMatchMoves_WithZeroHeapAllocations(byte playerCount)
    {
      WarmUpJitPaths();

      ProximityRollbackReconciler reconciler = new(FullMatchSnapshotCapacity , FullMatchCommandLogCapacity);
      reconciler.Initialise(TestSeed , playerCount);

      long allocatedBefore = GC.GetAllocatedBytesForCurrentThread();

      for(int cellIndex = StartIndex ; cellIndex < ProximityGameState.TotalCells ; cellIndex++)
      {
        byte expectedPlayerId = (byte)((cellIndex % playerCount) + PlayerIdIndexOffset);
        ProximityGameState currentState = reconciler.CurrentState;

        Assert.That(currentState.ActivePlayerId , Is.EqualTo(expectedPlayerId));

        PlaceTileCommand move = new() { CommandId = (uint)(cellIndex + FirstCellOffset) , TargetTick = currentState.SimulationTick , PlayerId = expectedPlayerId , CellIndex = (byte)cellIndex , TileValue = currentState.NextTileValue };
        bool accepted = reconciler.TrySubmitCommand(in move , out bool didRollback);

        Assert.That(accepted , Is.True);
        Assert.That(didRollback , Is.False);
      }

      ulong completedHash = reconciler.CurrentStateHash;
      MatchOutcome outcome = reconciler.CurrentMatchOutcome;

      PlaceTileCommand postMatchMove = new() { CommandId = (uint)(ProximityGameState.TotalCells + FirstCellOffset) , TargetTick = (uint)ProximityGameState.TotalCells , PlayerId = ProximityGameState.Player1Id , CellIndex = CellZero , TileValue = TileValueTen };
      bool postMatchAccepted = reconciler.TrySubmitCommand(in postMatchMove , out bool postMatchRollback);

      long allocatedBytes = GC.GetAllocatedBytesForCurrentThread() - allocatedBefore;
      ProximityGameState finalState = reconciler.CurrentState;

      Assert.That(allocatedBytes , Is.EqualTo(ZeroAllocatedBytes));
      Assert.That(finalState.MatchPhase , Is.EqualTo(MatchPhase.Completed));
      Assert.That(finalState.OccupiedCellCount , Is.EqualTo(ProximityGameState.TotalCells));
      Assert.That(finalState.TilesPlaced , Is.EqualTo(ProximityGameState.TotalCells));
      Assert.That(finalState.TilesDealt , Is.EqualTo(ProximityGameState.TotalCells));
      Assert.That(finalState.NextTileValue , Is.EqualTo(ProximityGameState.NoTileValue));
      Assert.That(outcome.IsCompleted , Is.True);
      Assert.That(postMatchAccepted , Is.False);
      Assert.That(postMatchRollback , Is.False);
      Assert.That(reconciler.CurrentStateHash , Is.EqualTo(completedHash));
    }

    [Test]
    public void InvalidMovesDuringActiveMatch_WrongTurnAndOccupiedCell_PreserveStateAndHash()
    {
      ProximityRollbackReconciler reconciler = new();
      reconciler.Initialise(TestSeed , ThreePlayers);

      PlaceTileCommand validMoveOne = new() { CommandId = CommandIdOne , TargetTick = TickZero , PlayerId = ProximityGameState.Player1Id , CellIndex = CellZero , TileValue = TileValueSix };
      Assert.That(reconciler.TrySubmitCommand(in validMoveOne , out _) , Is.True);

      ProximityGameState stateBefore = reconciler.CurrentState;
      ulong hashBefore = stateBefore.ComputeStateHash();

      PlaceTileCommand wrongTurnMove = new() { CommandId = CommandIdTwo , TargetTick = TickOne , PlayerId = ProximityGameState.Player3Id , CellIndex = CellOne , TileValue = TileValueTen };
      MoveValidationResult wrongTurnResult = wrongTurnMove.Execute(ref stateBefore);

      PlaceTileCommand occupiedCellMove = new() { CommandId = CommandIdThree , TargetTick = TickOne , PlayerId = ProximityGameState.Player2Id , CellIndex = CellZero , TileValue = TileValueTen };
      MoveValidationResult occupiedResult = occupiedCellMove.Execute(ref stateBefore);

      Assert.That(wrongTurnResult , Is.EqualTo(MoveValidationResult.WrongTurn));
      Assert.That(occupiedResult , Is.EqualTo(MoveValidationResult.CellOccupied));
      Assert.That(stateBefore.Equals(reconciler.CurrentState) , Is.True);
      Assert.That(stateBefore.ComputeStateHash() , Is.EqualTo(hashBefore));

      PlaceTileCommand validMoveTwo = new() { CommandId = CommandIdFour , TargetTick = TickOne , PlayerId = ProximityGameState.Player2Id , CellIndex = CellOne , TileValue = TileValueTen };
      MoveValidationResult validResult = validMoveTwo.Execute(ref stateBefore);

      Assert.That(validResult , Is.EqualTo(MoveValidationResult.Valid));
      Assert.That(stateBefore.ComputeStateHash() , Is.Not.EqualTo(hashBefore));
    }

    [Test]
    public void FourPeerOutOfOrderMatch_WithMultiPlayerCapturesAndBuffs_ConvergesToIdenticalHashAndOutcome_WithZeroHeapAllocations()
    {
      WarmUpJitPaths();

      ProximityRollbackReconciler canonicalPeer = new();
      ProximityRollbackReconciler reverseWavePeer = new();
      ProximityRollbackReconciler interleavedPeer = new();
      ProximityRollbackReconciler lateFirstMovePeer = new();

      canonicalPeer.Initialise(TestSeed , ProximityGameState.MaxPlayerCount , BudgetEightTiles);
      reverseWavePeer.Initialise(TestSeed , ProximityGameState.MaxPlayerCount , BudgetEightTiles);
      interleavedPeer.Initialise(TestSeed , ProximityGameState.MaxPlayerCount , BudgetEightTiles);
      lateFirstMovePeer.Initialise(TestSeed , ProximityGameState.MaxPlayerCount , BudgetEightTiles);

      PlaceTileCommand cmdOne = new() { CommandId = CommandIdOne , TargetTick = TickZero , PlayerId = ProximityGameState.Player1Id , CellIndex = CellZero , TileValue = TileValueSix };
      PlaceTileCommand cmdTwo = new() { CommandId = CommandIdTwo , TargetTick = TickZero , PlayerId = ProximityGameState.Player2Id , CellIndex = CellOne , TileValue = TileValueTen };
      PlaceTileCommand cmdThree = new() { CommandId = CommandIdThree , TargetTick = TickZero , PlayerId = ProximityGameState.Player3Id , CellIndex = CellTwo , TileValue = TileValueFourteen };
      PlaceTileCommand cmdFour = new() { CommandId = CommandIdFour , TargetTick = TickZero , PlayerId = ProximityGameState.Player4Id , CellIndex = CellThree , TileValue = TileValueEighteen };
      PlaceTileCommand cmdFive = new() { CommandId = CommandIdFive , TargetTick = TickFour , PlayerId = ProximityGameState.Player1Id , CellIndex = CellTwelve , TileValue = TileValueEight };
      PlaceTileCommand cmdSix = new() { CommandId = CommandIdSix , TargetTick = TickFour , PlayerId = ProximityGameState.Player2Id , CellIndex = CellThirteen , TileValue = TileValueTwelve };
      PlaceTileCommand cmdSeven = new() { CommandId = CommandIdSeven , TargetTick = TickFour , PlayerId = ProximityGameState.Player3Id , CellIndex = CellFourteen , TileValue = TileValueSixteen };
      PlaceTileCommand cmdEight = new() { CommandId = CommandIdEight , TargetTick = TickFour , PlayerId = ProximityGameState.Player4Id , CellIndex = CellFifteen , TileValue = TileValueTwenty };

      canonicalPeer.TrySubmitCommand(in cmdOne , out _);
      canonicalPeer.TrySubmitCommand(in cmdTwo , out _);
      canonicalPeer.TrySubmitCommand(in cmdThree , out _);
      canonicalPeer.TrySubmitCommand(in cmdFour , out _);
      canonicalPeer.TrySubmitCommand(in cmdFive , out _);
      canonicalPeer.TrySubmitCommand(in cmdSix , out _);
      canonicalPeer.TrySubmitCommand(in cmdSeven , out _);
      canonicalPeer.TrySubmitCommand(in cmdEight , out _);

      reverseWavePeer.TrySubmitCommand(in cmdFour , out _);
      reverseWavePeer.TrySubmitCommand(in cmdThree , out _);
      reverseWavePeer.TrySubmitCommand(in cmdTwo , out _);
      reverseWavePeer.TrySubmitCommand(in cmdOne , out _);
      reverseWavePeer.TrySubmitCommand(in cmdEight , out _);
      reverseWavePeer.TrySubmitCommand(in cmdSeven , out _);
      reverseWavePeer.TrySubmitCommand(in cmdSix , out _);
      reverseWavePeer.TrySubmitCommand(in cmdFive , out _);

      interleavedPeer.TrySubmitCommand(in cmdTwo , out _);
      interleavedPeer.TrySubmitCommand(in cmdFour , out _);
      interleavedPeer.TrySubmitCommand(in cmdOne , out _);
      interleavedPeer.TrySubmitCommand(in cmdThree , out _);
      interleavedPeer.TrySubmitCommand(in cmdSix , out _);
      interleavedPeer.TrySubmitCommand(in cmdEight , out _);
      interleavedPeer.TrySubmitCommand(in cmdFive , out _);
      interleavedPeer.TrySubmitCommand(in cmdSeven , out _);

      lateFirstMovePeer.TrySubmitCommand(in cmdTwo , out _);
      lateFirstMovePeer.TrySubmitCommand(in cmdThree , out _);
      lateFirstMovePeer.TrySubmitCommand(in cmdFour , out _);
      lateFirstMovePeer.TrySubmitCommand(in cmdFive , out _);
      lateFirstMovePeer.TrySubmitCommand(in cmdSix , out _);
      lateFirstMovePeer.TrySubmitCommand(in cmdSeven , out _);
      lateFirstMovePeer.TrySubmitCommand(in cmdEight , out _);

      long allocatedBefore = GC.GetAllocatedBytesForCurrentThread();
      bool lateAccepted = lateFirstMovePeer.TrySubmitCommand(in cmdOne , out bool lateDidRollback);
      ulong canonicalHash = canonicalPeer.CurrentStateHash;
      ulong reverseHash = reverseWavePeer.CurrentStateHash;
      ulong interleavedHash = interleavedPeer.CurrentStateHash;
      ulong lateHash = lateFirstMovePeer.CurrentStateHash;
      MatchOutcome canonicalOutcome = canonicalPeer.CurrentMatchOutcome;
      MatchOutcome lateOutcome = lateFirstMovePeer.CurrentMatchOutcome;
      long allocatedBytes = GC.GetAllocatedBytesForCurrentThread() - allocatedBefore;

      Assert.That(allocatedBytes , Is.EqualTo(ZeroAllocatedBytes));
      Assert.That(lateAccepted , Is.True);
      Assert.That(lateDidRollback , Is.True);
      Assert.That(canonicalPeer.CurrentState.SimulationTick , Is.EqualTo(TickEight));
      Assert.That(canonicalOutcome.IsCompleted , Is.True);
      Assert.That(reverseHash , Is.EqualTo(canonicalHash));
      Assert.That(interleavedHash , Is.EqualTo(canonicalHash));
      Assert.That(lateHash , Is.EqualTo(canonicalHash));
      Assert.That(lateOutcome.Equals(canonicalOutcome) , Is.True);
      Assert.That(lateFirstMovePeer.CurrentState.Equals(canonicalPeer.CurrentState) , Is.True);
    }

    [TestCase(ProximityGameState.MinPlayerCount)]
    [TestCase(ThreePlayers)]
    [TestCase(ProximityGameState.MaxPlayerCount)]
    public void EqualScoreMatchesAcrossAllPlayerCounts_ResolveAsDrawWithMatchingPeerHashes(byte playerCount)
    {
      ProximityRollbackReconciler peerA = new();
      ProximityRollbackReconciler peerB = new();
      peerA.Initialise(TestSeed , playerCount , playerCount);
      peerB.Initialise(TestSeed , playerCount , playerCount);

      for(byte i = StartIndex ; i < playerCount ; i++)
      {
        byte playerId = (byte)(i + PlayerIdIndexOffset);
        PlaceTileCommand move = new() { CommandId = (uint)(i + FirstCellOffset) , TargetTick = i , PlayerId = playerId , CellIndex = (byte)(i * DrawCellStride) , TileValue = DrawTileValue };

        peerA.TrySubmitCommand(in move , out _);
        peerB.TrySubmitCommand(in move , out _);
      }

      MatchOutcome outcome = peerA.CurrentMatchOutcome;

      Assert.That(outcome.IsCompleted , Is.True);
      Assert.That(outcome.IsDraw , Is.True);
      Assert.That(outcome.HasWinner , Is.False);
      Assert.That(outcome.WinnerPlayerId , Is.EqualTo(MatchOutcome.NoWinnerPlayerId));
      Assert.That(outcome.WinningScore , Is.EqualTo(DrawTileValue));
      Assert.That(outcome.TiedPlayerCount , Is.EqualTo(playerCount));
      Assert.That(peerA.CurrentStateHash , Is.EqualTo(peerB.CurrentStateHash));

      for(byte playerId = ProximityGameState.Player1Id ; playerId <= playerCount ; playerId++) { Assert.That(outcome.IsPlayerTiedForFirst(playerId) , Is.True); }
    }

    [Test]
    public void RulesetHotPathLoop_ValidateExecuteHashDealerAndOutcome_AllocatesZeroBytes()
    {
      WarmUpJitPaths();

      ProximityGameState state = new() { SimulationTick = TickZero , PlayerCount = ProximityGameState.MaxPlayerCount , ActivePlayerId = ProximityGameState.Player1Id , MatchPhase = MatchPhase.Playing , TileBudget = BudgetEightTiles , TileDealer = new(TestSeed) };
      ProximityTileDealer.TryDealNextTile(ref state , out _);

      long allocatedBefore = GC.GetAllocatedBytesForCurrentThread();

      for(int step = StartIndex ; step < BudgetEightTiles ; step++)
      {
        byte playerId = (byte)((step % ProximityGameState.MaxPlayerCount) + PlayerIdIndexOffset);
        PlaceTileCommand move = new() { CommandId = (uint)(step + FirstCellOffset) , TargetTick = state.SimulationTick , PlayerId = playerId , CellIndex = (byte)step , TileValue = state.NextTileValue };

        MoveValidationResult validation = ProximityRuleset.ValidateMove(in state , in move);
        MoveValidationResult execution = move.Execute(ref state);
        ulong hash = ProximityStateHasher.ComputeHash(in state);
        byte remaining = ProximityTileDealer.GetRemainingDeckTiles(in state);
        MatchOutcome outcome = ProximityRuleset.EvaluateMatchOutcome(in state);

        Assert.That(validation , Is.EqualTo(MoveValidationResult.Valid));
        Assert.That(execution , Is.EqualTo(MoveValidationResult.Valid));
        Assert.That(hash , Is.Not.EqualTo(ZeroAllocatedBytes));
        Assert.That(remaining , Is.LessThanOrEqualTo(BudgetEightTiles));
        Assert.That(outcome.IsCompleted , Is.EqualTo(step == BudgetEightTiles - FirstCellOffset));
      }

      long allocatedBytes = GC.GetAllocatedBytesForCurrentThread() - allocatedBefore;
      Assert.That(allocatedBytes , Is.EqualTo(ZeroAllocatedBytes));
    }

    private static void WarmUpJitPaths()
    {
      ProximityRollbackReconciler warmUp = new();
      warmUp.Initialise(TestSeed , ProximityGameState.MaxPlayerCount , BudgetEightTiles);

      PlaceTileCommand second = new() { CommandId = CommandIdTwo , TargetTick = TickZero , PlayerId = ProximityGameState.Player2Id , CellIndex = CellOne , TileValue = TileValueTen };
      PlaceTileCommand first = new() { CommandId = CommandIdOne , TargetTick = TickZero , PlayerId = ProximityGameState.Player1Id , CellIndex = CellZero , TileValue = TileValueSix };

      warmUp.TrySubmitCommand(in second , out _);
      warmUp.TrySubmitCommand(in first , out _);
      _ = warmUp.CurrentStateHash;
      _ = warmUp.CurrentMatchOutcome;

      ProximityGameState state = warmUp.CurrentState;
      _ = ProximityRuleset.ValidateMove(in state , in first);
      _ = ProximityTileDealer.GetRemainingDeckTiles(in state);
    }
  }
}