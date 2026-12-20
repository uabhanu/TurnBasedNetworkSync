namespace Tests.Editor.Simulation
{
  using NUnit.Framework;
  using Runtime.Commands;
  using Runtime.State;
  using System;

  [TestFixture]
  public sealed class XorShift32Tests
  {
    private const uint CustomSeed = 1337u;
    private const byte FirstCellIndex = 10;
    private const uint FirstCommandId = 1u;
    private const string IdenticalSequenceMessage = "Identically seeded dealers must draw the exact same tile sequence";
    private const uint InitialTick = 0u;
    private const string MaxTileBoundMessage = "Drawn tile must not exceed MaxTileValue (20)";
    private const string MinTileBoundMessage = "Drawn tile must be at least MinTileValue (1)";
    private const string RewoundDealerMatchMessage = "Rewound tile dealer must draw the identical next tile";
    private const string RollbackStateMatchMessage = "Re-simulated state after rollback must match original state bit-for-bit";
    private const int SampleIterations = 100;
    private const byte SecondCellIndex = 25;
    private const uint SecondCommandId = 2u;
    private const int StartIteration = 0;
    private const long ZeroAllocatedBytes = 0L;
    private const string ZeroAllocationMessage = "RNG progression and command re-execution must allocate 0 bytes";
    private const uint ZeroSeed = 0u;
    private const string ZeroSeedFallbackMessage = "Zero seed must safely fallback to DefaultSeed";

    [Test]
    public void NextTileValue_WithIdenticalSeeds_ProducesIdenticalSequenceWithinBounds()
    {
      XorShift32 dealerA = new(CustomSeed);
      XorShift32 dealerB = new(CustomSeed);
      XorShift32 zeroSeededDealer = new(ZeroSeed);

      Assert.AreEqual(XorShift32.DefaultSeed , zeroSeededDealer.State , ZeroSeedFallbackMessage);

      for(int i = StartIteration ; i < SampleIterations ; i++)
      {
        byte tileA = dealerA.NextTileValue();
        byte tileB = dealerB.NextTileValue();

        Assert.AreEqual(tileA , tileB , IdenticalSequenceMessage);
        Assert.GreaterOrEqual(tileA , ProximityGameState.MinTileValue , MinTileBoundMessage);
        Assert.LessOrEqual(tileA , ProximityGameState.MaxTileValue , MaxTileBoundMessage);
      }
    }

    [Test]
    public void ProximityGameState_SnapshotRollback_RewindsTileDealerDeterministicallyWithZeroAllocations()
    {
      ProximityGameState state = new() { SimulationTick = InitialTick , ActivePlayerId = ProximityGameState.Player1Id , TileDealer = new(CustomSeed) };
      state.DrawNextTile();

      // Snapshot state at Tick 0 before executing turns
      ProximityGameState snapshotAtTickZero = state;

      PlaceTileCommand firstMove = new() { CommandId = FirstCommandId , TargetTick = InitialTick , PlayerId = ProximityGameState.Player1Id , CellIndex = FirstCellIndex , TileValue = state.NextTileValue };
      firstMove.Execute(ref state);

      PlaceTileCommand secondMove = new() { CommandId = SecondCommandId , TargetTick = state.SimulationTick , PlayerId = ProximityGameState.Player2Id , CellIndex = SecondCellIndex , TileValue = state.NextTileValue };
      secondMove.Execute(ref state);

      // Rewind to Tick 0 snapshot and re-simulate under allocation profiling
      ProximityGameState rolledBackState = snapshotAtTickZero;

      long allocatedBefore = GC.GetAllocatedBytesForCurrentThread();
      firstMove.Execute(ref rolledBackState);
      secondMove.Execute(ref rolledBackState);
      long allocatedBytes = GC.GetAllocatedBytesForCurrentThread() - allocatedBefore;

      Assert.AreEqual(ZeroAllocatedBytes , allocatedBytes , ZeroAllocationMessage);
      Assert.IsTrue(state.Equals(rolledBackState) , RollbackStateMatchMessage);
      Assert.AreEqual(state.NextTileValue , rolledBackState.NextTileValue , RewoundDealerMatchMessage);
    }
  }
}