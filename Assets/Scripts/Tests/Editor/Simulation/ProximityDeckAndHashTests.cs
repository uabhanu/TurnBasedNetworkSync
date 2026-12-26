namespace Tests.Editor.Simulation
{
  using NUnit.Framework;
  using Runtime.Commands;
  using Runtime.Simulation;
  using Runtime.State;
  using System;

  [TestFixture]
  public sealed class ProximityDeckAndHashTests
  {
    private const byte BudgetFourTiles = 4;
    private const byte BudgetOneTile = 1;
    private const byte BudgetOverCapacity = 120;
    private const byte BudgetTenTiles = 10;
    private const byte BudgetThreeTiles = 3;
    private const byte CellForty = 40;
    private const byte CellOne = 1;
    private const byte CellThree = 3;
    private const byte CellTwenty = 20;
    private const byte CellTwo = 2;
    private const byte CellZero = 0;
    private const uint CommandIdFour = 4u;
    private const uint CommandIdOne = 1u;
    private const uint CommandIdThree = 3u;
    private const uint CommandIdTwo = 2u;
    private const byte ExpectedEightTiles = 8;
    private const byte ExpectedFortyEightPerPlayer = 48;
    private const byte ExpectedNineTiles = 9;
    private const uint ExpectedOneRollback = 1u;
    private const byte ExpectedOneTile = 1;
    private const byte ExpectedThirtyTwoPerPlayer = 32;
    private const byte ExpectedThreeTiles = 3;
    private const byte ExpectedTwentyFourPerPlayer = 24;
    private const byte ExpectedTwoTiles = 2;
    private const byte ExpectedZeroTiles = 0;
    private const byte IncrementOneByte = 1;
    private const uint IncrementOneTick = 1u;
    private const ushort IncrementOneStat = 1;
    private const int Player1Index = 0;
    private const int Player2Index = 1;
    private const int Player3Index = 2;
    private const int Player4Index = 3;
    private const uint TestSeed = 1337u;
    private const byte ThreePlayers = 3;
    private const uint TickOne = 1u;
    private const uint TickTwo = 2u;
    private const uint TickZero = 0u;
    private const byte TileValueEight = 8;
    private const byte TileValueFive = 5;
    private const byte TileValueSix = 6;
    private const byte TileValueSixteen = 16;
    private const byte TileValueTwelve = 12;
    private const long ZeroAllocatedBytes = 0L;

    [Test]
    public void ResolveFairDeckCapacity_AndTilesPerPlayer_DistributesEvenlyAcrossTwoThreeAndFourPlayers()
    {
      Assert.That(ProximityTileDealer.ResolveDeckCapacity(ProximityGameState.UnlimitedTileBudget) , Is.EqualTo(ProximityGameState.TotalCells));
      Assert.That(ProximityTileDealer.ResolveDeckCapacity(BudgetOverCapacity) , Is.EqualTo(ProximityGameState.TotalCells));
      Assert.That(ProximityTileDealer.ResolveDeckCapacity(BudgetTenTiles) , Is.EqualTo(BudgetTenTiles));

      Assert.That(ProximityTileDealer.ResolveFairDeckCapacity(ProximityGameState.MinPlayerCount) , Is.EqualTo(ProximityGameState.TotalCells));
      Assert.That(ProximityTileDealer.GetTilesPerPlayer(ProximityGameState.MinPlayerCount) , Is.EqualTo(ExpectedFortyEightPerPlayer));

      Assert.That(ProximityTileDealer.ResolveFairDeckCapacity(ThreePlayers) , Is.EqualTo(ProximityGameState.TotalCells));
      Assert.That(ProximityTileDealer.GetTilesPerPlayer(ThreePlayers) , Is.EqualTo(ExpectedThirtyTwoPerPlayer));

      Assert.That(ProximityTileDealer.ResolveFairDeckCapacity(ProximityGameState.MaxPlayerCount) , Is.EqualTo(ProximityGameState.TotalCells));
      Assert.That(ProximityTileDealer.GetTilesPerPlayer(ProximityGameState.MaxPlayerCount) , Is.EqualTo(ExpectedTwentyFourPerPlayer));

      Assert.That(ProximityTileDealer.ResolveFairDeckCapacity(ThreePlayers , BudgetTenTiles) , Is.EqualTo(ExpectedNineTiles));
      Assert.That(ProximityTileDealer.GetTilesPerPlayer(ThreePlayers , BudgetTenTiles) , Is.EqualTo(ExpectedThreeTiles));

      Assert.That(ProximityTileDealer.ResolveFairDeckCapacity(ProximityGameState.MaxPlayerCount , BudgetTenTiles) , Is.EqualTo(ExpectedEightTiles));
      Assert.That(ProximityTileDealer.GetTilesPerPlayer(ProximityGameState.MaxPlayerCount , BudgetTenTiles) , Is.EqualTo(ExpectedTwoTiles));

      Assert.That(ProximityTileDealer.ResolveFairDeckCapacity(ProximityGameState.MaxPlayerCount , BudgetOverCapacity) , Is.EqualTo(ProximityGameState.TotalCells));
      Assert.That(ProximityTileDealer.ResolveFairDeckCapacity(ThreePlayers , BudgetOneTile) , Is.EqualTo(ThreePlayers));
      Assert.That(ProximityTileDealer.GetTilesPerPlayer(ThreePlayers , BudgetOneTile) , Is.EqualTo(ExpectedOneTile));
    }

    [Test]
    public void TryDealNextTile_StopsAtDeckExhaustionWithoutAdvancingPrng_WithZeroHeapAllocations()
    {
      WarmUpJitPaths();

      ProximityGameState state = new() { PlayerCount = ThreePlayers , ActivePlayerId = ProximityGameState.Player1Id , MatchPhase = MatchPhase.Playing , TileBudget = BudgetThreeTiles , TileDealer = new(TestSeed) };

      long allocatedBefore = GC.GetAllocatedBytesForCurrentThread();

      bool dealtFirst = ProximityTileDealer.TryDealNextTile(ref state , out byte firstTile);
      byte remainingAfterFirst = ProximityTileDealer.GetRemainingDeckTiles(in state);

      bool dealtSecond = ProximityTileDealer.TryDealNextTile(ref state , out byte secondTile);
      byte remainingAfterSecond = ProximityTileDealer.GetRemainingDeckTiles(in state);

      bool dealtThird = ProximityTileDealer.TryDealNextTile(ref state , out byte thirdTile);
      byte remainingAfterThird = ProximityTileDealer.GetRemainingDeckTiles(in state);
      bool exhaustedAfterThird = ProximityTileDealer.IsDeckExhausted(in state);
      uint prngStateAtExhaustion = state.TileDealer.State;

      bool dealtFourth = ProximityTileDealer.TryDealNextTile(ref state , out byte fourthTile);

      long allocatedBytes = GC.GetAllocatedBytesForCurrentThread() - allocatedBefore;

      Assert.That(allocatedBytes , Is.EqualTo(ZeroAllocatedBytes));
      Assert.That(dealtFirst , Is.True);
      Assert.That(dealtSecond , Is.True);
      Assert.That(dealtThird , Is.True);
      Assert.That(firstTile , Is.InRange(ProximityGameState.MinTileValue , ProximityGameState.MaxTileValue));
      Assert.That(secondTile , Is.InRange(ProximityGameState.MinTileValue , ProximityGameState.MaxTileValue));
      Assert.That(thirdTile , Is.InRange(ProximityGameState.MinTileValue , ProximityGameState.MaxTileValue));
      Assert.That(remainingAfterFirst , Is.EqualTo(ExpectedTwoTiles));
      Assert.That(remainingAfterSecond , Is.EqualTo(ExpectedOneTile));
      Assert.That(remainingAfterThird , Is.EqualTo(ExpectedZeroTiles));
      Assert.That(exhaustedAfterThird , Is.True);
      Assert.That(dealtFourth , Is.False);
      Assert.That(fourthTile , Is.EqualTo(ProximityGameState.NoTileValue));
      Assert.That(state.NextTileValue , Is.EqualTo(ProximityGameState.NoTileValue));
      Assert.That(state.TilesDealt , Is.EqualTo(BudgetThreeTiles));
      Assert.That(state.TileDealer.State , Is.EqualTo(prngStateAtExhaustion));
    }

    [Test]
    public void ComputeHash_IsDeterministicAndSensitiveToEveryStateField_WithZeroHeapAllocations()
    {
      WarmUpJitPaths();

      ProximityRollbackReconciler reconciler = new();
      reconciler.Initialise(TestSeed , ProximityGameState.MaxPlayerCount);
      ProximityGameState baseline = reconciler.CurrentState;

      long allocatedBefore = GC.GetAllocatedBytesForCurrentThread();
      ulong baselineHash = ProximityStateHasher.ComputeHash(in baseline);
      ulong repeatHash = baseline.ComputeStateHash();
      long allocatedBytes = GC.GetAllocatedBytesForCurrentThread() - allocatedBefore;

      Assert.That(allocatedBytes , Is.EqualTo(ZeroAllocatedBytes));
      Assert.That(repeatHash , Is.EqualTo(baselineHash));

      ProximityGameState mutatedTick = baseline;
      mutatedTick.SimulationTick += IncrementOneTick;
      Assert.That(mutatedTick.ComputeStateHash() , Is.Not.EqualTo(baselineHash));

      ProximityGameState mutatedPlayerCount = baseline;
      mutatedPlayerCount.PlayerCount = ThreePlayers;
      Assert.That(mutatedPlayerCount.ComputeStateHash() , Is.Not.EqualTo(baselineHash));

      ProximityGameState mutatedActivePlayer = baseline;
      mutatedActivePlayer.ActivePlayerId = ProximityGameState.Player2Id;
      Assert.That(mutatedActivePlayer.ComputeStateHash() , Is.Not.EqualTo(baselineHash));

      ProximityGameState mutatedNextTile = baseline;
      mutatedNextTile.NextTileValue = baseline.NextTileValue == TileValueTwelve ? TileValueEight : TileValueTwelve;
      Assert.That(mutatedNextTile.ComputeStateHash() , Is.Not.EqualTo(baselineHash));

      ProximityGameState mutatedPhase = baseline;
      mutatedPhase.MatchPhase = MatchPhase.Completed;
      Assert.That(mutatedPhase.ComputeStateHash() , Is.Not.EqualTo(baselineHash));

      ProximityGameState mutatedOccupied = baseline;
      mutatedOccupied.OccupiedCellCount += IncrementOneByte;
      Assert.That(mutatedOccupied.ComputeStateHash() , Is.Not.EqualTo(baselineHash));

      ProximityGameState mutatedBudget = baseline;
      mutatedBudget.TileBudget = BudgetTenTiles;
      Assert.That(mutatedBudget.ComputeStateHash() , Is.Not.EqualTo(baselineHash));

      ProximityGameState mutatedDealt = baseline;
      mutatedDealt.TilesDealt += IncrementOneByte;
      Assert.That(mutatedDealt.ComputeStateHash() , Is.Not.EqualTo(baselineHash));

      ProximityGameState mutatedPlaced = baseline;
      mutatedPlaced.TilesPlaced += IncrementOneByte;
      Assert.That(mutatedPlaced.ComputeStateHash() , Is.Not.EqualTo(baselineHash));

      ProximityGameState mutatedDealer = baseline;
      mutatedDealer.TileDealer.NextUint();
      Assert.That(mutatedDealer.ComputeStateHash() , Is.Not.EqualTo(baselineHash));

      ProximityGameState mutatedOwner = baseline;
      mutatedOwner.Owners[CellForty] = ProximityGameState.Player4Id;
      Assert.That(mutatedOwner.ComputeStateHash() , Is.Not.EqualTo(baselineHash));

      ProximityGameState mutatedCellValue = baseline;
      mutatedCellValue.Values[CellForty] = TileValueTwelve;
      Assert.That(mutatedCellValue.ComputeStateHash() , Is.Not.EqualTo(baselineHash));

      ProximityGameState mutatedScore = baseline;
      mutatedScore.Scores[Player4Index] = IncrementOneStat;
      Assert.That(mutatedScore.ComputeStateHash() , Is.Not.EqualTo(baselineHash));

      ProximityGameState mutatedBuffs = baseline;
      mutatedBuffs.BuffUps[Player3Index] = IncrementOneStat;
      Assert.That(mutatedBuffs.ComputeStateHash() , Is.Not.EqualTo(baselineHash));

      ProximityGameState mutatedCaptures = baseline;
      mutatedCaptures.Captures[Player2Index] = IncrementOneStat;
      Assert.That(mutatedCaptures.ComputeStateHash() , Is.Not.EqualTo(baselineHash));

      ProximityGameState mutatedLosses = baseline;
      mutatedLosses.Losses[Player1Index] = IncrementOneStat;
      Assert.That(mutatedLosses.ComputeStateHash() , Is.Not.EqualTo(baselineHash));
    }

    [Test]
    public void OutOfOrderRollback_ProducesIdentical64BitStateHashAcrossPeers_WithZeroHeapAllocations()
    {
      WarmUpJitPaths();

      ProximityRollbackReconciler canonicalPeer = new();
      ProximityRollbackReconciler outOfOrderPeer = new();
      canonicalPeer.Initialise(TestSeed , ProximityGameState.MaxPlayerCount);
      outOfOrderPeer.Initialise(TestSeed , ProximityGameState.MaxPlayerCount);

      PlaceTileCommand cmdOne = new() { CommandId = CommandIdOne , TargetTick = TickZero , PlayerId = ProximityGameState.Player1Id , CellIndex = CellZero , TileValue = TileValueFive };
      PlaceTileCommand cmdTwo = new() { CommandId = CommandIdTwo , TargetTick = TickZero , PlayerId = ProximityGameState.Player2Id , CellIndex = CellOne , TileValue = TileValueEight };
      PlaceTileCommand cmdThree = new() { CommandId = CommandIdThree , TargetTick = TickOne , PlayerId = ProximityGameState.Player3Id , CellIndex = CellTwo , TileValue = TileValueTwelve };
      PlaceTileCommand cmdFour = new() { CommandId = CommandIdFour , TargetTick = TickTwo , PlayerId = ProximityGameState.Player4Id , CellIndex = CellThree , TileValue = TileValueSixteen };

      canonicalPeer.TrySubmitCommand(in cmdOne , out _);
      canonicalPeer.TrySubmitCommand(in cmdTwo , out _);
      canonicalPeer.TrySubmitCommand(in cmdThree , out _);
      canonicalPeer.TrySubmitCommand(in cmdFour , out _);

      outOfOrderPeer.TrySubmitCommand(in cmdTwo , out _);
      outOfOrderPeer.TrySubmitCommand(in cmdThree , out _);
      outOfOrderPeer.TrySubmitCommand(in cmdFour , out _);

      long allocatedBefore = GC.GetAllocatedBytesForCurrentThread();
      bool accepted = outOfOrderPeer.TrySubmitCommand(in cmdOne , out bool didRollback);
      ulong canonicalHash = canonicalPeer.CurrentStateHash;
      ulong reconciledHash = outOfOrderPeer.CurrentStateHash;
      long allocatedBytes = GC.GetAllocatedBytesForCurrentThread() - allocatedBefore;

      Assert.That(allocatedBytes , Is.EqualTo(ZeroAllocatedBytes));
      Assert.That(accepted , Is.True);
      Assert.That(didRollback , Is.True);
      Assert.That(outOfOrderPeer.RollbackCount , Is.EqualTo(ExpectedOneRollback));
      Assert.That(reconciledHash , Is.EqualTo(canonicalHash));
    }

    [Test]
    public void SnapshotRollback_RewindsTilesDealtAndRemainingDeckDeterministically()
    {
      ProximityRollbackReconciler canonicalPeer = new();
      ProximityRollbackReconciler rolledBackPeer = new();
      canonicalPeer.Initialise(TestSeed , ProximityGameState.MinPlayerCount , BudgetFourTiles);
      rolledBackPeer.Initialise(TestSeed , ProximityGameState.MinPlayerCount , BudgetFourTiles);

      Assert.That(rolledBackPeer.CurrentState.TilesDealt , Is.EqualTo(ExpectedOneTile));
      Assert.That(rolledBackPeer.CurrentState.RemainingDeckTiles , Is.EqualTo(ExpectedThreeTiles));

      PlaceTileCommand moveOne = new() { CommandId = CommandIdOne , TargetTick = TickZero , PlayerId = ProximityGameState.Player1Id , CellIndex = CellZero , TileValue = TileValueSix };
      PlaceTileCommand lateMoveTwo = new() { CommandId = CommandIdTwo , TargetTick = TickOne , PlayerId = ProximityGameState.Player2Id , CellIndex = CellOne , TileValue = TileValueTwelve };
      PlaceTileCommand speculativeMoveTwo = new() { CommandId = CommandIdThree , TargetTick = TickOne , PlayerId = ProximityGameState.Player2Id , CellIndex = CellTwenty , TileValue = TileValueEight };

      canonicalPeer.TrySubmitCommand(in moveOne , out _);
      canonicalPeer.TrySubmitCommand(in lateMoveTwo , out _);
      canonicalPeer.TrySubmitCommand(in speculativeMoveTwo , out _);

      rolledBackPeer.TrySubmitCommand(in moveOne , out _);
      rolledBackPeer.TrySubmitCommand(in speculativeMoveTwo , out _);
      rolledBackPeer.TrySubmitCommand(in lateMoveTwo , out bool didRollback);

      Assert.That(didRollback , Is.True);
      Assert.That(rolledBackPeer.CurrentState.TilesDealt , Is.EqualTo(ExpectedThreeTiles));
      Assert.That(rolledBackPeer.CurrentState.RemainingDeckTiles , Is.EqualTo(ExpectedOneTile));
      Assert.That(rolledBackPeer.CurrentState.TileDealer , Is.EqualTo(canonicalPeer.CurrentState.TileDealer));
      Assert.That(rolledBackPeer.CurrentStateHash , Is.EqualTo(canonicalPeer.CurrentStateHash));
    }

    private static void WarmUpJitPaths()
    {
      ProximityRollbackReconciler warmUp = new();
      warmUp.Initialise(TestSeed , ProximityGameState.MaxPlayerCount);

      PlaceTileCommand second = new() { CommandId = CommandIdTwo , TargetTick = TickZero , PlayerId = ProximityGameState.Player2Id , CellIndex = CellOne , TileValue = TileValueEight };
      PlaceTileCommand first = new() { CommandId = CommandIdOne , TargetTick = TickZero , PlayerId = ProximityGameState.Player1Id , CellIndex = CellZero , TileValue = TileValueFive };

      warmUp.TrySubmitCommand(in second , out _);
      warmUp.TrySubmitCommand(in first , out _);
      _ = warmUp.CurrentStateHash;

      ProximityGameState warmUpState = warmUp.CurrentState;
      _ = ProximityTileDealer.TryDealNextTile(ref warmUpState , out _);
      _ = ProximityTileDealer.GetRemainingDeckTiles(in warmUpState);
      _ = ProximityTileDealer.IsDeckExhausted(in warmUpState);
      _ = ProximityStateHasher.ComputeHash(in warmUpState);
    }
  }
}