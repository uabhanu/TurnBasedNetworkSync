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
    private const uint TestSeed = 1337u;
    private const uint TickZero = 0u;
    private const uint TickOne = 1u;
    private const uint TickTwo = 2u;
    private const uint TickThree = 3u;
    private const uint CommandIdZero = 0u;
    private const uint CommandIdOne = 1u;
    private const uint CommandIdTwo = 2u;
    private const uint CommandIdThree = 3u;
    private const uint CommandIdFour = 4u;
    private const uint ExpectedZeroRollbacks = 0u;
    private const uint ExpectedOneRollback = 1u;
    private const byte CellZero = 0;
    private const byte CellOne = 1;
    private const byte CellTwo = 2;
    private const byte CellThree = 3;
    private const byte CellFour = 4;
    private const byte LowTileValue = 4;
    private const byte MediumTileValue = 10;
    private const byte HighTileValue = 18;
    private const byte BuffedMediumTileValue = 11;
    private const ushort ExpectedOneStat = 1;
    private const int SmallSnapshotCapacity = 2;
    private const int SmallCommandLogCapacity = 16;
    private const long ZeroAllocatedBytes = 0L;

    [Test]
    public void SubmitInOrderCommands_AdvancesStateAndRecordsSnapshots_WithZeroHeapAllocations()
    {
      var reconciler = new ProximityRollbackReconciler();
      reconciler.Initialise(TestSeed);

      var warmUpCommand = new PlaceTileCommand { CommandId = CommandIdOne , TargetTick = TickZero , PlayerId = ProximityGameState.Player1Id , CellIndex = CellZero , TileValue = LowTileValue };

      bool warmUpAccepted = reconciler.TrySubmitCommand(in warmUpCommand , out bool warmUpRollback);
      Assert.That(warmUpAccepted , Is.True);
      Assert.That(warmUpRollback , Is.False);

      var measuredCommand = new PlaceTileCommand { CommandId = CommandIdTwo , TargetTick = TickOne , PlayerId = ProximityGameState.Player2Id , CellIndex = CellOne , TileValue = HighTileValue };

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
      var reconciler = new ProximityRollbackReconciler();
      reconciler.Initialise(TestSeed);

      // Move 1 (Tick 0): P1 places 4 at Cell 0
      var moveOne = new PlaceTileCommand { CommandId = CommandIdOne , TargetTick = TickZero , PlayerId = ProximityGameState.Player1Id , CellIndex = CellZero , TileValue = LowTileValue };
      reconciler.TrySubmitCommand(in moveOne , out _);

      // Move 2 (Tick 1): P2 places 18 at Cell 2 (far from Cell 0 -> no capture)
      var moveTwo = new PlaceTileCommand { CommandId = CommandIdTwo , TargetTick = TickOne , PlayerId = ProximityGameState.Player2Id , CellIndex = CellTwo , TileValue = HighTileValue };
      reconciler.TrySubmitCommand(in moveTwo , out _);

      // Late arrival (Tick 0, lower CommandId): P1 places 10 at Cell 1 (adjacent to Cell 0 and Cell 2)
      // Replayed order:
      //   1. lateCommand: P1 places 10 at Cell 1
      //   2. moveOne:     P1 places 4 at Cell 0 -> buffs P1's Cell 1 to 11 (P1 BuffUps = 1)
      //   3. moveTwo:     P2 places 18 at Cell 2 -> captures P1's Cell 1 (18 > 11) (P2 Captures = 1, P1 Losses = 1)
      var lateCommand = new PlaceTileCommand { CommandId = CommandIdZero , TargetTick = TickZero , PlayerId = ProximityGameState.Player1Id , CellIndex = CellOne , TileValue = MediumTileValue };

      long allocatedBefore = GC.GetAllocatedBytesForCurrentThread();
      bool accepted = reconciler.TrySubmitCommand(in lateCommand , out bool didRollback);
      long allocatedBytes = GC.GetAllocatedBytesForCurrentThread() - allocatedBefore;

      ProximityGameState finalState = reconciler.CurrentState;

      Assert.That(allocatedBytes , Is.EqualTo(ZeroAllocatedBytes));
      Assert.That(accepted , Is.True);
      Assert.That(didRollback , Is.True);
      Assert.That(reconciler.RollbackCount , Is.EqualTo(ExpectedOneRollback));
      Assert.That(finalState.SimulationTick , Is.EqualTo(TickThree));
      Assert.That(finalState.Values[CellOne] , Is.EqualTo(BuffedMediumTileValue));
      Assert.That(finalState.Owners[CellOne] , Is.EqualTo(ProximityGameState.Player2Id));
      Assert.That(finalState.BuffUpsP1 , Is.EqualTo(ExpectedOneStat));
      Assert.That(finalState.CapturesP2 , Is.EqualTo(ExpectedOneStat));
      Assert.That(finalState.LossesP1 , Is.EqualTo(ExpectedOneStat));
    }

    [Test]
    public void OutOfOrderCommandArrival_ConvergesToBitForBitIdenticalStateAcrossTwoPeers()
    {
      var inOrderPeer = new ProximityRollbackReconciler();
      var outOfOrderPeer = new ProximityRollbackReconciler();
      inOrderPeer.Initialise(TestSeed);
      outOfOrderPeer.Initialise(TestSeed);

      var cmdOne = new PlaceTileCommand { CommandId = CommandIdOne , TargetTick = TickZero , PlayerId = ProximityGameState.Player1Id , CellIndex = CellZero , TileValue = LowTileValue };
      var cmdTwo = new PlaceTileCommand { CommandId = CommandIdTwo , TargetTick = TickZero , PlayerId = ProximityGameState.Player2Id , CellIndex = CellOne , TileValue = HighTileValue };
      var cmdThree = new PlaceTileCommand { CommandId = CommandIdThree , TargetTick = TickOne , PlayerId = ProximityGameState.Player1Id , CellIndex = CellTwo , TileValue = MediumTileValue };

      // Peer 1 receives strictly in canonical order: 1 -> 2 -> 3
      inOrderPeer.TrySubmitCommand(in cmdOne , out _);
      inOrderPeer.TrySubmitCommand(in cmdTwo , out _);
      inOrderPeer.TrySubmitCommand(in cmdThree , out _);

      // Peer 2 receives 2 and 3 first, then 1 arrives late and triggers rollback + replay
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
      var reconciler = new ProximityRollbackReconciler();
      reconciler.Initialise(TestSeed);

      var command = new PlaceTileCommand { CommandId = CommandIdOne , TargetTick = TickZero , PlayerId = ProximityGameState.Player1Id , CellIndex = CellZero , TileValue = MediumTileValue };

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
      var reconciler = new ProximityRollbackReconciler(SmallSnapshotCapacity , SmallCommandLogCapacity);
      reconciler.Initialise(TestSeed);

      var moveOne = new PlaceTileCommand { CommandId = CommandIdOne , TargetTick = TickZero , PlayerId = ProximityGameState.Player1Id , CellIndex = CellZero , TileValue = LowTileValue };
      var moveTwo = new PlaceTileCommand { CommandId = CommandIdTwo , TargetTick = TickOne , PlayerId = ProximityGameState.Player2Id , CellIndex = CellOne , TileValue = MediumTileValue };
      var moveThree = new PlaceTileCommand { CommandId = CommandIdThree , TargetTick = TickTwo , PlayerId = ProximityGameState.Player1Id , CellIndex = CellTwo , TileValue = HighTileValue };

      reconciler.TrySubmitCommand(in moveOne , out _);
      reconciler.TrySubmitCommand(in moveTwo , out _);
      reconciler.TrySubmitCommand(in moveThree , out _);

      ProximityGameState stateBeforeExpiredPacket = reconciler.CurrentState;

      // Tick 0 has been overwritten by capacity = 2 (buffer retains only Ticks 2 & 3)
      var expiredCommand = new PlaceTileCommand { CommandId = CommandIdZero , TargetTick = TickZero , PlayerId = ProximityGameState.Player2Id , CellIndex = CellFour , TileValue = MediumTileValue };

      bool accepted = reconciler.TrySubmitCommand(in expiredCommand , out bool didRollback);

      Assert.That(accepted , Is.False);
      Assert.That(didRollback , Is.False);
      Assert.That(reconciler.RollbackCount , Is.EqualTo(ExpectedZeroRollbacks));
      Assert.That(reconciler.CurrentState.Equals(stateBeforeExpiredPacket) , Is.True);
    }

    [Test]
    public void SubmitFutureCommandThenMissingCommand_ExecutesInOrderWithoutRollback()
    {
      var reconciler = new ProximityRollbackReconciler();
      reconciler.Initialise(TestSeed);

      var futureCommand = new PlaceTileCommand { CommandId = CommandIdFour , TargetTick = TickOne , PlayerId = ProximityGameState.Player2Id , CellIndex = CellThree , TileValue = HighTileValue };

      bool futureAccepted = reconciler.TrySubmitCommand(in futureCommand , out bool futureRollback);
      Assert.That(futureAccepted , Is.True);
      Assert.That(futureRollback , Is.False);
      Assert.That(reconciler.CurrentState.SimulationTick , Is.EqualTo(TickZero));

      var missingCommand = new PlaceTileCommand { CommandId = CommandIdOne , TargetTick = TickZero , PlayerId = ProximityGameState.Player1Id , CellIndex = CellTwo , TileValue = LowTileValue };

      bool missingAccepted = reconciler.TrySubmitCommand(in missingCommand , out bool missingRollback);

      Assert.That(missingAccepted , Is.True);
      Assert.That(missingRollback , Is.False);
      Assert.That(reconciler.RollbackCount , Is.EqualTo(ExpectedZeroRollbacks));
      Assert.That(reconciler.CurrentState.SimulationTick , Is.EqualTo(TickTwo));
      Assert.That(reconciler.CurrentState.Owners[CellTwo] , Is.EqualTo(ProximityGameState.Player2Id));
      Assert.That(reconciler.CurrentState.CapturesP2 , Is.EqualTo(ExpectedOneStat));
    }
  }
}