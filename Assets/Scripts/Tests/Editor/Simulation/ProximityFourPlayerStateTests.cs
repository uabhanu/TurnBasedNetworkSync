namespace Tests.Editor.Simulation
{
  using NUnit.Framework;
  using Runtime.Commands;
  using Runtime.Simulation;
  using Runtime.State;
  using System;

  [TestFixture]
  public sealed class ProximityFourPlayerStateTests
  {
    private const byte CellOne = 1;
    private const byte CellThirteen = 13;
    private const byte CellThree = 3;
    private const byte CellTwelve = 12;
    private const byte CellTwentyEight = 28;
    private const byte CellTwentySix = 26;
    private const byte CellThirty = 30;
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
    private const ushort ExpectedFourStat = 4;
    private const uint ExpectedOneRollback = 1u;
    private const ushort ExpectedOneStat = 1;
    private const ushort ExpectedScoreFiftyFour = 54;
    private const ushort ExpectedScoreFour = 4;
    private const ushort ExpectedScoreSix = 6;
    private const ushort ExpectedScoreTen = 10;
    private const ushort ExpectedScoreThirtyTwo = 32;
    private const ushort ExpectedTwoStat = 2;
    private const uint ExpectedZeroRollbacks = 0u;
    private const ushort ExpectedZeroStat = 0;
    private const byte OverMaxPlayerCount = 5;
    private const uint TestSeed = 1337u;
    private const byte ThreePlayers = 3;
    private const uint TickEight = 8u;
    private const uint TickFive = 5u;
    private const uint TickFour = 4u;
    private const uint TickOne = 1u;
    private const uint TickSeven = 7u;
    private const uint TickSix = 6u;
    private const uint TickThree = 3u;
    private const uint TickTwo = 2u;
    private const uint TickZero = 0u;
    private const byte TileValueEight = 8;
    private const byte TileValueEighteen = 18;
    private const byte TileValueFive = 5;
    private const byte TileValueFour = 4;
    private const byte TileValueFourteen = 14;
    private const byte TileValueSeven = 7;
    private const byte TileValueSix = 6;
    private const byte TileValueSixteen = 16;
    private const byte TileValueTen = 10;
    private const byte TileValueTwelve = 12;
    private const byte UnderMinPlayerCountOne = 1;
    private const byte UnderMinPlayerCountZero = 0;
    private const long ZeroAllocatedBytes = 0L;

    [Test]
    public void Initialise_ClampsPlayerCountBetweenTwoAndFour()
    {
      ProximityRollbackReconciler reconciler = new();

      reconciler.Initialise(TestSeed , UnderMinPlayerCountZero);
      Assert.That(reconciler.CurrentState.PlayerCount , Is.EqualTo(ProximityGameState.MinPlayerCount));

      reconciler.Initialise(TestSeed , UnderMinPlayerCountOne);
      Assert.That(reconciler.CurrentState.PlayerCount , Is.EqualTo(ProximityGameState.MinPlayerCount));

      reconciler.Initialise(TestSeed , ProximityGameState.MinPlayerCount);
      Assert.That(reconciler.CurrentState.PlayerCount , Is.EqualTo(ProximityGameState.MinPlayerCount));

      reconciler.Initialise(TestSeed , ThreePlayers);
      Assert.That(reconciler.CurrentState.PlayerCount , Is.EqualTo(ThreePlayers));

      reconciler.Initialise(TestSeed , ProximityGameState.MaxPlayerCount);
      Assert.That(reconciler.CurrentState.PlayerCount , Is.EqualTo(ProximityGameState.MaxPlayerCount));

      reconciler.Initialise(TestSeed , OverMaxPlayerCount);
      Assert.That(reconciler.CurrentState.PlayerCount , Is.EqualTo(ProximityGameState.MaxPlayerCount));
    }

    [Test]
    public void ThreePlayerMatch_CyclesTurnsAndTracksIndependentStats_WithZeroHeapAllocations()
    {
      WarmUpJitPaths();

      ProximityRollbackReconciler reconciler = new();
      reconciler.Initialise(TestSeed , ThreePlayers);

      PlaceTileCommand moveOne = new() { CommandId = CommandIdOne , TargetTick = TickZero , PlayerId = ProximityGameState.Player1Id , CellIndex = CellZero , TileValue = TileValueSix };
      PlaceTileCommand moveTwo = new() { CommandId = CommandIdTwo , TargetTick = TickOne , PlayerId = ProximityGameState.Player2Id , CellIndex = CellOne , TileValue = TileValueTen };
      PlaceTileCommand moveThree = new() { CommandId = CommandIdThree , TargetTick = TickTwo , PlayerId = ProximityGameState.Player3Id , CellIndex = CellTwo , TileValue = TileValueFourteen };
      PlaceTileCommand moveFour = new() { CommandId = CommandIdFour , TargetTick = TickThree , PlayerId = ProximityGameState.Player1Id , CellIndex = CellThree , TileValue = TileValueEighteen };

      long allocatedBefore = GC.GetAllocatedBytesForCurrentThread();

      reconciler.TrySubmitCommand(in moveOne , out _);
      byte activeAfterOne = reconciler.CurrentState.ActivePlayerId;

      reconciler.TrySubmitCommand(in moveTwo , out _);
      byte activeAfterTwo = reconciler.CurrentState.ActivePlayerId;

      reconciler.TrySubmitCommand(in moveThree , out _);
      byte activeAfterThree = reconciler.CurrentState.ActivePlayerId;

      reconciler.TrySubmitCommand(in moveFour , out _);

      long allocatedBytes = GC.GetAllocatedBytesForCurrentThread() - allocatedBefore;
      ProximityGameState finalState = reconciler.CurrentState;

      Assert.That(allocatedBytes , Is.EqualTo(ZeroAllocatedBytes));
      Assert.That(activeAfterOne , Is.EqualTo(ProximityGameState.Player2Id));
      Assert.That(activeAfterTwo , Is.EqualTo(ProximityGameState.Player3Id));
      Assert.That(activeAfterThree , Is.EqualTo(ProximityGameState.Player1Id));
      Assert.That(finalState.ActivePlayerId , Is.EqualTo(ProximityGameState.Player2Id));
      Assert.That(finalState.SimulationTick , Is.EqualTo(TickFour));
      Assert.That(finalState.GetScore(ProximityGameState.Player1Id) , Is.EqualTo(ExpectedScoreThirtyTwo));
      Assert.That(finalState.GetScore(ProximityGameState.Player2Id) , Is.EqualTo(ExpectedScoreSix));
      Assert.That(finalState.GetScore(ProximityGameState.Player3Id) , Is.EqualTo(ExpectedScoreTen));
      Assert.That(finalState.GetScore(ProximityGameState.Player4Id) , Is.EqualTo(ExpectedZeroStat));
      Assert.That(finalState.GetCaptures(ProximityGameState.Player1Id) , Is.EqualTo(ExpectedOneStat));
      Assert.That(finalState.GetCaptures(ProximityGameState.Player2Id) , Is.EqualTo(ExpectedOneStat));
      Assert.That(finalState.GetCaptures(ProximityGameState.Player3Id) , Is.EqualTo(ExpectedOneStat));
      Assert.That(finalState.GetLosses(ProximityGameState.Player1Id) , Is.EqualTo(ExpectedOneStat));
      Assert.That(finalState.GetLosses(ProximityGameState.Player2Id) , Is.EqualTo(ExpectedOneStat));
      Assert.That(finalState.GetLosses(ProximityGameState.Player3Id) , Is.EqualTo(ExpectedOneStat));
      Assert.That(finalState.GetLosses(ProximityGameState.Player4Id) , Is.EqualTo(ExpectedZeroStat));
    }

    [Test]
    public void FourPlayerMatch_CyclesTurnsAndResolvesMultiPlayerCapturesAndBuffs_WithZeroHeapAllocations()
    {
      WarmUpJitPaths();

      ProximityRollbackReconciler reconciler = new();
      reconciler.Initialise(TestSeed , ProximityGameState.MaxPlayerCount);

      PlaceTileCommand moveOne = new() { CommandId = CommandIdOne , TargetTick = TickZero , PlayerId = ProximityGameState.Player1Id , CellIndex = CellZero , TileValue = TileValueFive };
      PlaceTileCommand moveTwo = new() { CommandId = CommandIdTwo , TargetTick = TickOne , PlayerId = ProximityGameState.Player2Id , CellIndex = CellTwo , TileValue = TileValueSeven };
      PlaceTileCommand moveThree = new() { CommandId = CommandIdThree , TargetTick = TickTwo , PlayerId = ProximityGameState.Player3Id , CellIndex = CellTwelve , TileValue = TileValueTen };
      PlaceTileCommand moveFour = new() { CommandId = CommandIdFour , TargetTick = TickThree , PlayerId = ProximityGameState.Player4Id , CellIndex = CellOne , TileValue = TileValueSixteen };
      PlaceTileCommand moveFive = new() { CommandId = CommandIdFive , TargetTick = TickFour , PlayerId = ProximityGameState.Player1Id , CellIndex = CellTwentySix , TileValue = TileValueFour };
      PlaceTileCommand moveSix = new() { CommandId = CommandIdSix , TargetTick = TickFive , PlayerId = ProximityGameState.Player2Id , CellIndex = CellTwentyEight , TileValue = TileValueFour };
      PlaceTileCommand moveSeven = new() { CommandId = CommandIdSeven , TargetTick = TickSix , PlayerId = ProximityGameState.Player3Id , CellIndex = CellThirty , TileValue = TileValueFour };
      PlaceTileCommand moveEight = new() { CommandId = CommandIdEight , TargetTick = TickSeven , PlayerId = ProximityGameState.Player4Id , CellIndex = CellThirteen , TileValue = TileValueEight };

      long allocatedBefore = GC.GetAllocatedBytesForCurrentThread();

      reconciler.TrySubmitCommand(in moveOne , out _);
      reconciler.TrySubmitCommand(in moveTwo , out _);
      reconciler.TrySubmitCommand(in moveThree , out _);
      byte activeBeforeP4 = reconciler.CurrentState.ActivePlayerId;

      reconciler.TrySubmitCommand(in moveFour , out _);
      byte activeAfterP4 = reconciler.CurrentState.ActivePlayerId;

      reconciler.TrySubmitCommand(in moveFive , out _);
      reconciler.TrySubmitCommand(in moveSix , out _);
      reconciler.TrySubmitCommand(in moveSeven , out _);
      reconciler.TrySubmitCommand(in moveEight , out _);

      long allocatedBytes = GC.GetAllocatedBytesForCurrentThread() - allocatedBefore;
      ProximityGameState finalState = reconciler.CurrentState;

      Assert.That(allocatedBytes , Is.EqualTo(ZeroAllocatedBytes));
      Assert.That(activeBeforeP4 , Is.EqualTo(ProximityGameState.Player4Id));
      Assert.That(activeAfterP4 , Is.EqualTo(ProximityGameState.Player1Id));
      Assert.That(finalState.ActivePlayerId , Is.EqualTo(ProximityGameState.Player1Id));
      Assert.That(finalState.SimulationTick , Is.EqualTo(TickEight));
      Assert.That(finalState.GetScore(ProximityGameState.Player1Id) , Is.EqualTo(ExpectedZeroStat));
      Assert.That(finalState.GetScore(ProximityGameState.Player2Id) , Is.EqualTo(ExpectedScoreFour));
      Assert.That(finalState.GetScore(ProximityGameState.Player3Id) , Is.EqualTo(ExpectedScoreFour));
      Assert.That(finalState.GetScore(ProximityGameState.Player4Id) , Is.EqualTo(ExpectedScoreFiftyFour));
      Assert.That(finalState.GetBuffUps(ProximityGameState.Player4Id) , Is.EqualTo(ExpectedFourStat));
      Assert.That(finalState.GetCaptures(ProximityGameState.Player3Id) , Is.EqualTo(ExpectedOneStat));
      Assert.That(finalState.GetCaptures(ProximityGameState.Player4Id) , Is.EqualTo(ExpectedFourStat));
      Assert.That(finalState.GetLosses(ProximityGameState.Player1Id) , Is.EqualTo(ExpectedTwoStat));
      Assert.That(finalState.GetLosses(ProximityGameState.Player2Id) , Is.EqualTo(ExpectedOneStat));
      Assert.That(finalState.GetLosses(ProximityGameState.Player3Id) , Is.EqualTo(ExpectedTwoStat));
      Assert.That(finalState.GetLosses(ProximityGameState.Player4Id) , Is.EqualTo(ExpectedZeroStat));
    }

    [Test]
    public void FourPlayerOutOfOrderRollback_ConvergesIdenticallyAcrossTwoPeers_WithZeroHeapAllocations()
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
      long allocatedBytes = GC.GetAllocatedBytesForCurrentThread() - allocatedBefore;

      Assert.That(allocatedBytes , Is.EqualTo(ZeroAllocatedBytes));
      Assert.That(accepted , Is.True);
      Assert.That(didRollback , Is.True);
      Assert.That(outOfOrderPeer.RollbackCount , Is.EqualTo(ExpectedOneRollback));
      Assert.That(outOfOrderPeer.CurrentState.SimulationTick , Is.EqualTo(TickFour));
      Assert.That(outOfOrderPeer.CurrentState.Equals(canonicalPeer.CurrentState) , Is.True);
    }

    [Test]
    public void CommandFromInactivePlayerSeat_IsRejectedWithoutRollback()
    {
      ProximityRollbackReconciler twoPlayerReconciler = new();
      twoPlayerReconciler.Initialise(TestSeed , ProximityGameState.MinPlayerCount);
      ProximityGameState initialTwoPlayerState = twoPlayerReconciler.CurrentState;

      PlaceTileCommand playerThreeCommand = new() { CommandId = CommandIdOne , TargetTick = TickZero , PlayerId = ProximityGameState.Player3Id , CellIndex = CellZero , TileValue = TileValueTen };
      bool acceptedInTwoPlayer = twoPlayerReconciler.TrySubmitCommand(in playerThreeCommand , out bool didRollbackTwoPlayer);

      Assert.That(acceptedInTwoPlayer , Is.False);
      Assert.That(didRollbackTwoPlayer , Is.False);
      Assert.That(twoPlayerReconciler.RollbackCount , Is.EqualTo(ExpectedZeroRollbacks));
      Assert.That(twoPlayerReconciler.CurrentState.Equals(initialTwoPlayerState) , Is.True);

      ProximityRollbackReconciler threePlayerReconciler = new();
      threePlayerReconciler.Initialise(TestSeed , ThreePlayers);
      ProximityGameState initialThreePlayerState = threePlayerReconciler.CurrentState;

      PlaceTileCommand playerFourCommand = new() { CommandId = CommandIdTwo , TargetTick = TickZero , PlayerId = ProximityGameState.Player4Id , CellIndex = CellOne , TileValue = TileValueTen };
      bool acceptedInThreePlayer = threePlayerReconciler.TrySubmitCommand(in playerFourCommand , out bool didRollbackThreePlayer);

      Assert.That(acceptedInThreePlayer , Is.False);
      Assert.That(didRollbackThreePlayer , Is.False);
      Assert.That(threePlayerReconciler.RollbackCount , Is.EqualTo(ExpectedZeroRollbacks));
      Assert.That(threePlayerReconciler.CurrentState.Equals(initialThreePlayerState) , Is.True);
    }

    private static void WarmUpJitPaths()
    {
      ProximityRollbackReconciler warmUp = new();
      warmUp.Initialise(TestSeed , ProximityGameState.MaxPlayerCount);

      PlaceTileCommand warmUpSecond = new() { CommandId = CommandIdTwo , TargetTick = TickZero , PlayerId = ProximityGameState.Player2Id , CellIndex = CellOne , TileValue = TileValueEight };
      PlaceTileCommand warmUpFirst = new() { CommandId = CommandIdOne , TargetTick = TickZero , PlayerId = ProximityGameState.Player1Id , CellIndex = CellZero , TileValue = TileValueFive };

      warmUp.TrySubmitCommand(in warmUpSecond , out _);
      warmUp.TrySubmitCommand(in warmUpFirst , out _);
      _ = warmUp.CurrentState.Equals(warmUp.CurrentState);
    }
  }
}