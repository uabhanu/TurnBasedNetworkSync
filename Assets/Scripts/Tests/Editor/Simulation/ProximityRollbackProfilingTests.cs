namespace Tests.Editor.Simulation
{
  using NUnit.Framework;
  using Runtime.Commands;
  using Runtime.Simulation;
  using Runtime.State;
  using System;

  [TestFixture]
  public sealed class ProximityRollbackProfilingTests
  {
    private const byte BaseTileValue = 6;
    private const byte BuffedProtectionTileValue = 11;
    private const byte CellEight = 8;
    private const byte CellFive = 5;
    private const byte CellFour = 4;
    private const byte CellOne = 1;
    private const byte CellSeven = 7;
    private const byte CellSix = 6;
    private const byte CellThirty = 30;
    private const byte CellThree = 3;
    private const byte CellTwelve = 12;
    private const byte CellTwenty = 20;
    private const byte CellTwo = 2;
    private const byte CellZero = 0;
    private const uint CommandIdEight = 8u;
    private const uint CommandIdFive = 5u;
    private const uint CommandIdFour = 4u;
    private const uint CommandIdNine = 9u;
    private const uint CommandIdOne = 1u;
    private const uint CommandIdSeven = 7u;
    private const uint CommandIdSix = 6u;
    private const uint CommandIdThree = 3u;
    private const uint CommandIdTwo = 2u;
    private const int CommandsPerPair = 2;
    private const uint ExpectedInterleavedRollbacks = 3u;
    private const uint ExpectedMultiWaveFinalTick = 9u;
    private const uint ExpectedOneRollback = 1u;
    private const ushort ExpectedOneStat = 1;
    private const uint ExpectedReversalFinalTick = 4u;
    private const uint ExpectedReverseWaveRollbacks = 6u;
    private const uint ExpectedWrappedFinalTick = 12u;
    private const uint ExpectedZeroRollbacks = 0u;
    private const ushort ExpectedZeroStat = 0;
    private const byte FillerTileValue = 5;
    private const byte FriendlyBuffSourceValue = 4;
    private const byte HighTileValue = 18;
    private const byte MediumTileValue = 10;
    private const int OneOffset = 1;
    private const int ParityDivisor = 2;
    private const int ParityRemainderZero = 0;
    private const byte ProtectedTileInitialValue = 10;
    private const byte SpeculativeCaptureTileValue = 11;
    private const int SustainedPairCount = 20;
    private const uint SustainedPairIdOffsetFirst = 2u;
    private const uint SustainedPairIdOffsetLate = 1u;
    private const uint TestSeed = 1337u;
    private const uint TickOne = 1u;
    private const uint TickSix = 6u;
    private const uint TickThree = 3u;
    private const uint TickTwo = 2u;
    private const uint TickZero = 0u;
    private const byte TileValueEight = 8;
    private const byte TileValueFifteen = 15;
    private const byte TileValueFourteen = 14;
    private const byte TileValueNine = 9;
    private const byte TileValueRangeStep = 2;
    private const byte TileValueSixteen = 16;
    private const byte TileValueStepCount = 6;
    private const byte TileValueTwelve = 12;
    private const uint WrappedCommandIdStep = 2u;
    private const int WrappedInitialMoveCount = 12;
    private const uint WrappedLateCommandId = 17u;
    private const int WrappedLateInsertAfterIndex = 8;
    private const uint WrappedLateTargetTick = 8u;
    private const int WrappedLogCapacity = 32;
    private const int WrappedSnapshotCapacity = 8;
    private const long ZeroAllocatedBytes = 0L;
    private const int ZeroCount = 0;
    private const int ZeroIndex = 0;

    [Test]
    public void LateFriendlyBuffCommand_ReversesSpeculativeCapture_WithZeroHeapAllocations()
    {
      WarmUpJitPaths();

      ProximityRollbackReconciler reconciler = new();
      reconciler.Initialise(TestSeed);

      PlaceTileCommand initialTile = new() { CommandId = CommandIdOne , TargetTick = TickZero , PlayerId = ProximityGameState.Player1Id , CellIndex = CellOne , TileValue = ProtectedTileInitialValue };
      PlaceTileCommand nonAdjacentP2Move = new() { CommandId = CommandIdTwo , TargetTick = TickOne , PlayerId = ProximityGameState.Player2Id , CellIndex = CellTwenty , TileValue = FillerTileValue };
      PlaceTileCommand speculativeP1Move = new() { CommandId = CommandIdFour , TargetTick = TickTwo , PlayerId = ProximityGameState.Player1Id , CellIndex = CellThirty , TileValue = FriendlyBuffSourceValue };
      PlaceTileCommand speculativeCapture = new() { CommandId = CommandIdFive , TargetTick = TickThree , PlayerId = ProximityGameState.Player2Id , CellIndex = CellTwo , TileValue = SpeculativeCaptureTileValue };

      reconciler.TrySubmitCommand(in initialTile , out _);
      reconciler.TrySubmitCommand(in nonAdjacentP2Move , out _);
      reconciler.TrySubmitCommand(in speculativeP1Move , out _);
      reconciler.TrySubmitCommand(in speculativeCapture , out _);

      ProximityGameState speculativeState = reconciler.CurrentState;
      Assert.That(speculativeState.Owners[CellOne] , Is.EqualTo(ProximityGameState.Player2Id));
      Assert.That(speculativeState.CapturesP2 , Is.EqualTo(ExpectedOneStat));
      Assert.That(speculativeState.LossesP1 , Is.EqualTo(ExpectedOneStat));

      PlaceTileCommand lateFriendlyBuff = new() { CommandId = CommandIdThree , TargetTick = TickTwo , PlayerId = ProximityGameState.Player1Id , CellIndex = CellZero , TileValue = FriendlyBuffSourceValue };

      long allocatedBefore = GC.GetAllocatedBytesForCurrentThread();
      bool accepted = reconciler.TrySubmitCommand(in lateFriendlyBuff , out bool didRollback);
      long allocatedBytes = GC.GetAllocatedBytesForCurrentThread() - allocatedBefore;

      ProximityGameState reconciledState = reconciler.CurrentState;

      Assert.That(allocatedBytes , Is.EqualTo(ZeroAllocatedBytes));
      Assert.That(accepted , Is.True);
      Assert.That(didRollback , Is.True);
      Assert.That(reconciler.RollbackCount , Is.EqualTo(ExpectedOneRollback));
      Assert.That(reconciledState.SimulationTick , Is.EqualTo(ExpectedReversalFinalTick));
      Assert.That(reconciledState.Owners[CellOne] , Is.EqualTo(ProximityGameState.Player1Id));
      Assert.That(reconciledState.Values[CellOne] , Is.EqualTo(BuffedProtectionTileValue));
      Assert.That(reconciledState.Owners[CellZero] , Is.EqualTo(ProximityGameState.Player1Id));
      Assert.That(reconciledState.Owners[CellThirty] , Is.EqualTo(ProximityGameState.EmptyOwner));
      Assert.That(reconciledState.BuffUpsP1 , Is.EqualTo(ExpectedOneStat));
      Assert.That(reconciledState.CapturesP2 , Is.EqualTo(ExpectedZeroStat));
      Assert.That(reconciledState.LossesP1 , Is.EqualTo(ExpectedZeroStat));
    }

    [Test]
    public void MultiWaveOutOfOrderSequences_ConvergeIdenticallyAcrossThreePeers_WithZeroHeapAllocations()
    {
      WarmUpJitPaths();

      ProximityRollbackReconciler canonicalPeer = new();
      ProximityRollbackReconciler reverseWavePeer = new();
      ProximityRollbackReconciler interleavedLatePeer = new();
      canonicalPeer.Initialise(TestSeed);
      reverseWavePeer.Initialise(TestSeed);
      interleavedLatePeer.Initialise(TestSeed);

      PlaceTileCommand cmdZero = new() { CommandId = CommandIdOne , TargetTick = TickZero , PlayerId = ProximityGameState.Player1Id , CellIndex = CellZero , TileValue = BaseTileValue };
      PlaceTileCommand cmdOne = new() { CommandId = CommandIdTwo , TargetTick = TickZero , PlayerId = ProximityGameState.Player2Id , CellIndex = CellOne , TileValue = MediumTileValue };
      PlaceTileCommand cmdTwo = new() { CommandId = CommandIdThree , TargetTick = TickZero , PlayerId = ProximityGameState.Player1Id , CellIndex = CellTwo , TileValue = TileValueFourteen };
      PlaceTileCommand cmdThree = new() { CommandId = CommandIdFour , TargetTick = TickThree , PlayerId = ProximityGameState.Player2Id , CellIndex = CellThree , TileValue = TileValueEight };
      PlaceTileCommand cmdFour = new() { CommandId = CommandIdFive , TargetTick = TickThree , PlayerId = ProximityGameState.Player1Id , CellIndex = CellFour , TileValue = TileValueTwelve };
      PlaceTileCommand cmdFive = new() { CommandId = CommandIdSix , TargetTick = TickThree , PlayerId = ProximityGameState.Player2Id , CellIndex = CellFive , TileValue = TileValueSixteen };
      PlaceTileCommand cmdSix = new() { CommandId = CommandIdSeven , TargetTick = TickSix , PlayerId = ProximityGameState.Player1Id , CellIndex = CellSix , TileValue = TileValueNine };
      PlaceTileCommand cmdSeven = new() { CommandId = CommandIdEight , TargetTick = TickSix , PlayerId = ProximityGameState.Player2Id , CellIndex = CellSeven , TileValue = TileValueFifteen };
      PlaceTileCommand cmdEight = new() { CommandId = CommandIdNine , TargetTick = TickSix , PlayerId = ProximityGameState.Player1Id , CellIndex = CellEight , TileValue = HighTileValue };

      long allocatedBefore = GC.GetAllocatedBytesForCurrentThread();

      canonicalPeer.TrySubmitCommand(in cmdZero , out _);
      canonicalPeer.TrySubmitCommand(in cmdOne , out _);
      canonicalPeer.TrySubmitCommand(in cmdTwo , out _);
      canonicalPeer.TrySubmitCommand(in cmdThree , out _);
      canonicalPeer.TrySubmitCommand(in cmdFour , out _);
      canonicalPeer.TrySubmitCommand(in cmdFive , out _);
      canonicalPeer.TrySubmitCommand(in cmdSix , out _);
      canonicalPeer.TrySubmitCommand(in cmdSeven , out _);
      canonicalPeer.TrySubmitCommand(in cmdEight , out _);

      reverseWavePeer.TrySubmitCommand(in cmdTwo , out _);
      reverseWavePeer.TrySubmitCommand(in cmdOne , out _);
      reverseWavePeer.TrySubmitCommand(in cmdZero , out _);
      reverseWavePeer.TrySubmitCommand(in cmdFive , out _);
      reverseWavePeer.TrySubmitCommand(in cmdFour , out _);
      reverseWavePeer.TrySubmitCommand(in cmdThree , out _);
      reverseWavePeer.TrySubmitCommand(in cmdEight , out _);
      reverseWavePeer.TrySubmitCommand(in cmdSeven , out _);
      reverseWavePeer.TrySubmitCommand(in cmdSix , out _);

      interleavedLatePeer.TrySubmitCommand(in cmdOne , out _);
      interleavedLatePeer.TrySubmitCommand(in cmdTwo , out _);
      interleavedLatePeer.TrySubmitCommand(in cmdFour , out _);
      interleavedLatePeer.TrySubmitCommand(in cmdFive , out _);
      interleavedLatePeer.TrySubmitCommand(in cmdSeven , out _);
      interleavedLatePeer.TrySubmitCommand(in cmdEight , out _);
      interleavedLatePeer.TrySubmitCommand(in cmdZero , out _);
      interleavedLatePeer.TrySubmitCommand(in cmdThree , out _);
      interleavedLatePeer.TrySubmitCommand(in cmdSix , out _);

      long allocatedBytes = GC.GetAllocatedBytesForCurrentThread() - allocatedBefore;

      Assert.That(allocatedBytes , Is.EqualTo(ZeroAllocatedBytes));
      Assert.That(canonicalPeer.RollbackCount , Is.EqualTo(ExpectedZeroRollbacks));
      Assert.That(reverseWavePeer.RollbackCount , Is.EqualTo(ExpectedReverseWaveRollbacks));
      Assert.That(interleavedLatePeer.RollbackCount , Is.EqualTo(ExpectedInterleavedRollbacks));
      Assert.That(canonicalPeer.CurrentState.SimulationTick , Is.EqualTo(ExpectedMultiWaveFinalTick));
      Assert.That(reverseWavePeer.CurrentState.Equals(canonicalPeer.CurrentState) , Is.True);
      Assert.That(interleavedLatePeer.CurrentState.Equals(canonicalPeer.CurrentState) , Is.True);
    }

    [Test]
    public void SustainedOutOfOrderRollbackLoop_MaintainsZeroHeapAllocationPerTick()
    {
      WarmUpJitPaths();

      ProximityRollbackReconciler reconciler = new();
      reconciler.Initialise(TestSeed);

      bool allAccepted = true;
      int observedRollbacks = ZeroCount;
      long maxBytesPerStep = ZeroAllocatedBytes;
      long totalAllocatedBytes = ZeroAllocatedBytes;

      for(int pair = ZeroIndex ; pair < SustainedPairCount ; pair++)
      {
        uint baseTick = (uint)(pair * CommandsPerPair);
        PlaceTileCommand firstCommand = new() { CommandId = baseTick + SustainedPairIdOffsetFirst , TargetTick = baseTick , PlayerId = ProximityGameState.Player2Id , CellIndex = (byte)(baseTick + OneOffset) , TileValue = MediumTileValue };
        PlaceTileCommand lateCommand = new() { CommandId = baseTick + SustainedPairIdOffsetLate , TargetTick = baseTick , PlayerId = ProximityGameState.Player1Id , CellIndex = (byte)baseTick , TileValue = HighTileValue };

        long beforeFirst = GC.GetAllocatedBytesForCurrentThread();
        bool firstAccepted = reconciler.TrySubmitCommand(in firstCommand , out bool firstRollback);
        long firstBytes = GC.GetAllocatedBytesForCurrentThread() - beforeFirst;

        long beforeLate = GC.GetAllocatedBytesForCurrentThread();
        bool lateAccepted = reconciler.TrySubmitCommand(in lateCommand , out bool lateRollback);
        long lateBytes = GC.GetAllocatedBytesForCurrentThread() - beforeLate;

        allAccepted = allAccepted && firstAccepted && lateAccepted && !firstRollback;

        if(lateRollback) { observedRollbacks++; }

        if(firstBytes > maxBytesPerStep) { maxBytesPerStep = firstBytes; }

        if(lateBytes > maxBytesPerStep) { maxBytesPerStep = lateBytes; }

        totalAllocatedBytes += firstBytes + lateBytes;
      }

      uint expectedRollbacks = (uint)SustainedPairCount;
      uint expectedFinalTick = (uint)(SustainedPairCount * CommandsPerPair);

      Assert.That(totalAllocatedBytes , Is.EqualTo(ZeroAllocatedBytes));
      Assert.That(maxBytesPerStep , Is.EqualTo(ZeroAllocatedBytes));
      Assert.That(allAccepted , Is.True);
      Assert.That(observedRollbacks , Is.EqualTo(SustainedPairCount));
      Assert.That(reconciler.RollbackCount , Is.EqualTo(expectedRollbacks));
      Assert.That(reconciler.CurrentState.SimulationTick , Is.EqualTo(expectedFinalTick));
    }

    [Test]
    public void DeepRollbackAcrossSnapshotRingWraparound_ConvergesWithCanonicalPeer_WithZeroHeapAllocations()
    {
      WarmUpJitPaths();

      ProximityRollbackReconciler canonicalPeer = new(WrappedSnapshotCapacity , WrappedLogCapacity);
      ProximityRollbackReconciler wrappedPeer = new(WrappedSnapshotCapacity , WrappedLogCapacity);
      canonicalPeer.Initialise(TestSeed);
      wrappedPeer.Initialise(TestSeed);

      PlaceTileCommand lateCommand = new() { CommandId = WrappedLateCommandId , TargetTick = WrappedLateTargetTick , PlayerId = ProximityGameState.Player1Id , CellIndex = CellTwelve , TileValue = HighTileValue };

      for(int i = ZeroIndex ; i < WrappedInitialMoveCount ; i++)
      {
        if(i == WrappedLateInsertAfterIndex) { canonicalPeer.TrySubmitCommand(in lateCommand , out _); }

        PlaceTileCommand move = CreateWrappedMove(i);
        canonicalPeer.TrySubmitCommand(in move , out _);
        wrappedPeer.TrySubmitCommand(in move , out _);
      }

      long allocatedBefore = GC.GetAllocatedBytesForCurrentThread();
      bool accepted = wrappedPeer.TrySubmitCommand(in lateCommand , out bool didRollback);
      long allocatedBytes = GC.GetAllocatedBytesForCurrentThread() - allocatedBefore;

      Assert.That(allocatedBytes , Is.EqualTo(ZeroAllocatedBytes));
      Assert.That(accepted , Is.True);
      Assert.That(didRollback , Is.True);
      Assert.That(wrappedPeer.RollbackCount , Is.EqualTo(ExpectedOneRollback));
      Assert.That(canonicalPeer.RollbackCount , Is.EqualTo(ExpectedZeroRollbacks));
      Assert.That(wrappedPeer.CurrentState.SimulationTick , Is.EqualTo(ExpectedWrappedFinalTick));
      Assert.That(wrappedPeer.CurrentState.Owners[CellTwelve] , Is.EqualTo(ProximityGameState.Player1Id));
      Assert.That(wrappedPeer.CurrentState.Owners[CellEight] , Is.EqualTo(ProximityGameState.EmptyOwner));
      Assert.That(wrappedPeer.CurrentState.Equals(canonicalPeer.CurrentState) , Is.True);
    }

    private static PlaceTileCommand CreateWrappedMove(int index)
    {
      byte playerId = index % ParityDivisor == ParityRemainderZero ? ProximityGameState.Player1Id : ProximityGameState.Player2Id;
      byte tileValue = (byte)(BaseTileValue + index % TileValueStepCount * TileValueRangeStep);

      return new() { CommandId = (uint)((index + OneOffset) * WrappedCommandIdStep) , TargetTick = (uint)index , PlayerId = playerId , CellIndex = (byte)index , TileValue = tileValue };
    }

    private static void WarmUpJitPaths()
    {
      ProximityRollbackReconciler warmUp = new();
      warmUp.Initialise(TestSeed);

      PlaceTileCommand warmUpSecond = new() { CommandId = CommandIdTwo , TargetTick = TickZero , PlayerId = ProximityGameState.Player2Id , CellIndex = CellOne , TileValue = MediumTileValue };
      PlaceTileCommand warmUpFirst = new() { CommandId = CommandIdOne , TargetTick = TickZero , PlayerId = ProximityGameState.Player1Id , CellIndex = CellZero , TileValue = BaseTileValue };

      warmUp.TrySubmitCommand(in warmUpSecond , out _);
      warmUp.TrySubmitCommand(in warmUpFirst , out _);
      _ = warmUp.CurrentState.Equals(warmUp.CurrentState);
    }
  }
}