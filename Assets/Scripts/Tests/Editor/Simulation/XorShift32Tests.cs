namespace Tests.Editor.Simulation
{
  using NUnit.Framework;
  using Runtime.Commands;
  using Runtime.State;
  using System;

  public class XorShift32Tests
  {
    private const uint CustomSeed = 1337u;
    private const uint ZeroSeed = 0u;
    private const int SampleIterations = 100;

    private const uint InitialTick = 0u;
    private const uint FirstCommandId = 1u;
    private const uint SecondCommandId = 2u;
    private const byte FirstCellIndex = 10;
    private const byte SecondCellIndex = 25;
    private const long ZeroAllocatedBytes = 0L;

    [Test]
    public void NextTileValue_WithIdenticalSeeds_ProducesIdenticalSequenceWithinBounds()
    {
      var dealerA = new XorShift32(CustomSeed);
      var dealerB = new XorShift32(CustomSeed);
      var zeroSeededDealer = new XorShift32(ZeroSeed);

      Assert.AreEqual(XorShift32.DefaultSeed , zeroSeededDealer.State , "Zero seed must safely fallback to DefaultSeed");

      for(int i = 0 ; i < SampleIterations ; i++)
      {
        byte tileA = dealerA.NextTileValue();
        byte tileB = dealerB.NextTileValue();

        Assert.AreEqual(tileA , tileB , "Identically seeded dealers must draw the exact same tile sequence");
        Assert.GreaterOrEqual(tileA , ProximityGameState.MinTileValue , "Drawn tile must be at least MinTileValue (1)");
        Assert.LessOrEqual(tileA , ProximityGameState.MaxTileValue , "Drawn tile must not exceed MaxTileValue (20)");
      }
    }

    [Test]
    public void ProximityGameState_SnapshotRollback_RewindsTileDealerDeterministicallyWithZeroAllocations()
    {
      var state = new ProximityGameState { SimulationTick = InitialTick , ActivePlayerId = ProximityGameState.Player1Id , TileDealer = new XorShift32(CustomSeed) };
      state.DrawNextTile();

      // Snapshot state at Tick 0 before executing turns
      ProximityGameState snapshotAtTickZero = state;

      var firstMove = new PlaceTileCommand { CommandId = FirstCommandId , TargetTick = InitialTick , PlayerId = ProximityGameState.Player1Id , CellIndex = FirstCellIndex , TileValue = state.NextTileValue };
      firstMove.Execute(ref state);

      var secondMove = new PlaceTileCommand { CommandId = SecondCommandId , TargetTick = state.SimulationTick , PlayerId = ProximityGameState.Player2Id , CellIndex = SecondCellIndex , TileValue = state.NextTileValue };
      secondMove.Execute(ref state);

      // Rewind to Tick 0 snapshot and re-simulate under allocation profiling
      ProximityGameState rolledBackState = snapshotAtTickZero;

      long allocatedBefore = GC.GetAllocatedBytesForCurrentThread();
      firstMove.Execute(ref rolledBackState);
      secondMove.Execute(ref rolledBackState);
      long allocatedBytes = GC.GetAllocatedBytesForCurrentThread() - allocatedBefore;

      Assert.AreEqual(ZeroAllocatedBytes , allocatedBytes , "RNG progression and command re-execution must allocate 0 bytes");
      Assert.IsTrue(state.Equals(rolledBackState) , "Re-simulated state after rollback must match original state bit-for-bit");
      Assert.AreEqual(state.NextTileValue , rolledBackState.NextTileValue , "Rewound tile dealer must draw the identical next tile");
    }
  }
}