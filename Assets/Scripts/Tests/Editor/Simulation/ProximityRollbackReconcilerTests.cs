namespace Tests.Editor.Simulation
{
  using NUnit.Framework;
  using Runtime.Commands;
  using Runtime.Simulation;
  using Runtime.State;
  using System;

  [TestFixture]
  public sealed class ProximityRollbackReconcilerTests
  {
    private const byte BuffedMediumTileValue = 11;
    private const byte CellFour = 4;
    private const byte CellOne = 1;
    private const byte CellThirty = 30;
    private const byte CellThree = 3;
    private const byte CellTwenty = 20;
    private const byte CellTwo = 2;
    private const byte CellZero = 0;
    private const uint CommandIdFive = 5u;
    private const uint CommandIdFour = 4u;
    private const uint CommandIdOne = 1u;
    private const uint CommandIdThree = 3u;
    private const uint CommandIdTwo = 2u;
    private const uint CommandIdZero = 0u;
    private const uint ExpectedOneRollback = 1u;
    private const ushort ExpectedOneStat = 1;
    private const uint ExpectedZeroRollbacks = 0u;
    private const byte HighTileValue = 18;
    private const byte LowTileValue = 4;
    private const byte MediumTileValue = 10;
    private const int SmallCommandLogCapacity = 16;
    private const int SmallSnapshotCapacity = 2;
    private const uint TestSeed = 1337u;
    private const uint TickFour = 4u;
    private const uint TickOne = 1u;
    private const uint TickThree = 3u;
    private const uint TickTwo = 2u;
    private const uint TickZero = 0u;
    private const long ZeroAllocatedBytes = 0L;

    [Test]
    public void SubmitInOrderCommands_AdvancesStateAndRecordsSnapshots_WithZeroHeapAllocations()
    {
      ProximityRollbackReconciler reconciler = new();
      reconciler.Initialise(TestSeed);

      PlaceTileCommand warmUpCommand = new() { CommandId = CommandIdOne , TargetTick = TickZero , PlayerId = ProximityGameState.Player1Id , CellIndex = CellZero , TileValue = LowTileValue };

      bool warmUpAccepted = reconciler.TrySubmitCommand(in warmUpCommand , out bool warmUpRollback);
      Assert.That(warmUpAccepted , Is.True);
      Assert.That(warmUpRollback , Is.False);

      PlaceTileCommand measuredCommand = new() { CommandId = CommandIdTwo , TargetTick = TickOne , PlayerId = ProximityGameState.Player2Id , CellIndex = CellOne , TileValue = HighTileValue };

      long allocatedBefore = GC.GetAllocatedBytesForCurrentThread();
      bool accepted = reconciler.TrySubmitCommand(in measuredCommand , out bool didRollback);
      long allocatedBytes = GC.GetAllocatedBytesForCurrentThread() - allocatedBefore;

      Assert.That(allocatedBytes , Is.EqualTo(ZeroAllocatedBytes));
      Assert.That(accepted , Is.True);
      Assert.That(didRollback , Is.False);
      Assert.That(reconciler.RollbackCount , Is.EqualTo(ExpectedZeroRollbacks));
      Assert.That(reconciler.CurrentState.SimulationTick , Is.EqualTo(TickTwo));
      Assert.That(reconciler.TryGetSnapshot(TickZero , out ProximityGameState tickZeroSnapshot) , Is.True);
      Assert.That(tickZeroSnapshot.Owners[CellZero] , Is.EqualTo(ProximityGameState.EmptyOwner));
      Assert.That(reconciler.TryGetSnapshot(TickOne , out ProximityGameState tickOneSnapshot) , Is.True);
      Assert.That(tickOneSnapshot.Owners[CellZero] , Is.EqualTo(ProximityGameState.Player1Id));
    }

    [Test]
    public void SubmitLateCommand_RollsBackAndReplaysDeterministically_WithZeroHeapAllocations()
    {
      WarmUpRollbackPaths();

      ProximityRollbackReconciler reconciler = new();
      reconciler.Initialise(TestSeed);

      PlaceTileCommand moveOne = new() { CommandId = CommandIdOne , TargetTick = TickZero , PlayerId = ProximityGameState.Player1Id , CellIndex = CellOne , TileValue = MediumTileValue };
      PlaceTileCommand moveTwo = new() { CommandId = CommandIdTwo , TargetTick = TickOne , PlayerId = ProximityGameState.Player2Id , CellIndex = CellTwenty , TileValue = LowTileValue };
      PlaceTileCommand speculativeMoveThree = new() { CommandId = CommandIdFour , TargetTick = TickTwo , PlayerId = ProximityGameState.Player1Id , CellIndex = CellThirty , TileValue = LowTileValue };
      PlaceTileCommand moveFour = new() { CommandId = CommandIdFive , TargetTick = TickThree , PlayerId = ProximityGameState.Player2Id , CellIndex = CellTwo , TileValue = HighTileValue };

      reconciler.TrySubmitCommand(in moveOne , out _);
      reconciler.TrySubmitCommand(in moveTwo , out _);
      reconciler.TrySubmitCommand(in speculativeMoveThree , out _);
      reconciler.TrySubmitCommand(in moveFour , out _);

      PlaceTileCommand lateCommand = new() { CommandId = CommandIdThree , TargetTick = TickTwo , PlayerId = ProximityGameState.Player1Id , CellIndex = CellZero , TileValue = LowTileValue };

      long allocatedBefore = GC.GetAllocatedBytesForCurrentThread();
      bool accepted = reconciler.TrySubmitCommand(in lateCommand , out bool didRollback);
      long allocatedBytes = GC.GetAllocatedBytesForCurrentThread() - allocatedBefore;

      ProximityGameState finalState = reconciler.CurrentState;

      Assert.That(allocatedBytes , Is.EqualTo(ZeroAllocatedBytes));
      Assert.That(accepted , Is.True);
      Assert.That(didRollback , Is.True);
      Assert.That(reconciler.RollbackCount , Is.EqualTo(ExpectedOneRollback));
      Assert.That(finalState.SimulationTick , Is.EqualTo(TickFour));
      Assert.That(finalState.Values[CellOne] , Is.EqualTo(BuffedMediumTileValue));
      Assert.That(finalState.Owners[CellOne] , Is.EqualTo(ProximityGameState.Player2Id));
      Assert.That(finalState.Owners[CellZero] , Is.EqualTo(ProximityGameState.Player1Id));
      Assert.That(finalState.Owners[CellThirty] , Is.EqualTo(ProximityGameState.EmptyOwner));
      Assert.That(finalState.BuffUpsP1 , Is.EqualTo(ExpectedOneStat));
      Assert.That(finalState.CapturesP2 , Is.EqualTo(ExpectedOneStat));
      Assert.That(finalState.LossesP1 , Is.EqualTo(ExpectedOneStat));
    }

    [Test]
    public void OutOfOrderCommandArrival_ConvergesToBitForBitIdenticalStateAcrossTwoPeers()
    {
      ProximityRollbackReconciler inOrderPeer = new();
      ProximityRollbackReconciler outOfOrderPeer = new();
      inOrderPeer.Initialise(TestSeed);
      outOfOrderPeer.Initialise(TestSeed);

      PlaceTileCommand cmdOne = new() { CommandId = CommandIdOne , TargetTick = TickZero , PlayerId = ProximityGameState.Player1Id , CellIndex = CellZero , TileValue = LowTileValue };
      PlaceTileCommand cmdTwo = new() { CommandId = CommandIdTwo , TargetTick = TickZero , PlayerId = ProximityGameState.Player2Id , CellIndex = CellOne , TileValue = HighTileValue };
      PlaceTileCommand cmdThree = new() { CommandId = CommandIdThree , TargetTick = TickOne , PlayerId = ProximityGameState.Player1Id , CellIndex = CellTwo , TileValue = MediumTileValue };

      inOrderPeer.TrySubmitCommand(in cmdOne , out _);
      inOrderPeer.TrySubmitCommand(in cmdTwo , out _);
      inOrderPeer.TrySubmitCommand(in cmdThree , out _);

      outOfOrderPeer.TrySubmitCommand(in cmdTwo , out _);
      outOfOrderPeer.TrySubmitCommand(in cmdThree , out _);
      outOfOrderPeer.TrySubmitCommand(in cmdOne , out bool didRollback);

      Assert.That(didRollback , Is.True);
      Assert.That(outOfOrderPeer.RollbackCount , Is.EqualTo(ExpectedOneRollback));
      Assert.That(outOfOrderPeer.CurrentState.SimulationTick , Is.EqualTo(TickThree));
      Assert.That(outOfOrderPeer.CurrentState.Equals(inOrderPeer.CurrentState) , Is.True);
    }

    [Test]
    public void SubmitDuplicateCommand_IsIgnoredWithoutRollback()
    {
      ProximityRollbackReconciler reconciler = new();
      reconciler.Initialise(TestSeed);

      PlaceTileCommand command = new() { CommandId = CommandIdOne , TargetTick = TickZero , PlayerId = ProximityGameState.Player1Id , CellIndex = CellZero , TileValue = MediumTileValue };

      bool firstAccepted = reconciler.TrySubmitCommand(in command , out _);
      ProximityGameState stateAfterFirst = reconciler.CurrentState;

      bool duplicateAccepted = reconciler.TrySubmitCommand(in command , out bool didRollback);

      Assert.That(firstAccepted , Is.True);
      Assert.That(duplicateAccepted , Is.False);
      Assert.That(didRollback , Is.False);
      Assert.That(reconciler.RollbackCount , Is.EqualTo(ExpectedZeroRollbacks));
      Assert.That(reconciler.CurrentState.Equals(stateAfterFirst) , Is.True);
    }

    [Test]
    public void SubmitLateCommandOutsideSnapshotCapacity_ReturnsFalseWithoutCorruptingState()
    {
      ProximityRollbackReconciler reconciler = new(SmallSnapshotCapacity , SmallCommandLogCapacity);
      reconciler.Initialise(TestSeed);

      PlaceTileCommand moveOne = new() { CommandId = CommandIdOne , TargetTick = TickZero , PlayerId = ProximityGameState.Player1Id , CellIndex = CellZero , TileValue = LowTileValue };
      PlaceTileCommand moveTwo = new() { CommandId = CommandIdTwo , TargetTick = TickOne , PlayerId = ProximityGameState.Player2Id , CellIndex = CellOne , TileValue = MediumTileValue };
      PlaceTileCommand moveThree = new() { CommandId = CommandIdThree , TargetTick = TickTwo , PlayerId = ProximityGameState.Player1Id , CellIndex = CellTwo , TileValue = HighTileValue };

      reconciler.TrySubmitCommand(in moveOne , out _);
      reconciler.TrySubmitCommand(in moveTwo , out _);
      reconciler.TrySubmitCommand(in moveThree , out _);

      ProximityGameState stateBeforeExpiredPacket = reconciler.CurrentState;
      PlaceTileCommand expiredCommand = new() { CommandId = CommandIdZero , TargetTick = TickZero , PlayerId = ProximityGameState.Player2Id , CellIndex = CellFour , TileValue = MediumTileValue };

      bool accepted = reconciler.TrySubmitCommand(in expiredCommand , out bool didRollback);

      Assert.That(accepted , Is.False);
      Assert.That(didRollback , Is.False);
      Assert.That(reconciler.RollbackCount , Is.EqualTo(ExpectedZeroRollbacks));
      Assert.That(reconciler.CurrentState.Equals(stateBeforeExpiredPacket) , Is.True);
    }

    [Test]
    public void SubmitFutureCommandThenMissingCommand_ExecutesInOrderWithoutRollback()
    {
      ProximityRollbackReconciler reconciler = new();
      reconciler.Initialise(TestSeed);

      PlaceTileCommand futureCommand = new() { CommandId = CommandIdFour , TargetTick = TickOne , PlayerId = ProximityGameState.Player2Id , CellIndex = CellThree , TileValue = HighTileValue };

      bool futureAccepted = reconciler.TrySubmitCommand(in futureCommand , out bool futureRollback);
      Assert.That(futureAccepted , Is.True);
      Assert.That(futureRollback , Is.False);
      Assert.That(reconciler.CurrentState.SimulationTick , Is.EqualTo(TickZero));

      PlaceTileCommand missingCommand = new() { CommandId = CommandIdOne , TargetTick = TickZero , PlayerId = ProximityGameState.Player1Id , CellIndex = CellTwo , TileValue = LowTileValue };

      bool missingAccepted = reconciler.TrySubmitCommand(in missingCommand , out bool missingRollback);

      Assert.That(missingAccepted , Is.True);
      Assert.That(missingRollback , Is.False);
      Assert.That(reconciler.RollbackCount , Is.EqualTo(ExpectedZeroRollbacks));
      Assert.That(reconciler.CurrentState.SimulationTick , Is.EqualTo(TickTwo));
      Assert.That(reconciler.CurrentState.Owners[CellTwo] , Is.EqualTo(ProximityGameState.Player2Id));
      Assert.That(reconciler.CurrentState.CapturesP2 , Is.EqualTo(ExpectedOneStat));
    }

    private static void WarmUpRollbackPaths()
    {
      ProximityRollbackReconciler warmUp = new();
      warmUp.Initialise(TestSeed);

      PlaceTileCommand warmUpSecond = new() { CommandId = CommandIdTwo , TargetTick = TickZero , PlayerId = ProximityGameState.Player2Id , CellIndex = CellOne , TileValue = MediumTileValue };
      PlaceTileCommand warmUpFirst = new() { CommandId = CommandIdOne , TargetTick = TickZero , PlayerId = ProximityGameState.Player1Id , CellIndex = CellZero , TileValue = LowTileValue };

      warmUp.TrySubmitCommand(in warmUpSecond , out _);
      warmUp.TrySubmitCommand(in warmUpFirst , out _);
    }
  }
}