namespace Tests.Editor.Simulation
{
  using Architecture.Core.Simulation;
  using NUnit.Framework;

  [TestFixture]
  public sealed class SimulationContextTests
  {
    private const int ExpectedInitialTurnNumber = 1;
    private const uint ExplicitStartingTick = 250u;
    private const uint TwoTickSteps = 2u;

    [Test]
    public void CreateEmptyContext_InitializesWithDefaultValues()
    {
      SimulationContext context = MockSimulationContextFactory.CreateEmptyContext();

      Assert.AreEqual(SimulationConstants.InitialTick , context.CurrentTick);
      Assert.AreEqual(SimulationConstants.DefaultInitialPlayerId , context.ActivePlayerId);
      Assert.AreEqual(ExpectedInitialTurnNumber , context.TurnNumber);
    }

    [Test]
    public void CreateEmptyContext_WithExplicitStartingTick_SetsTickDirectly()
    {
      SimulationContext context = MockSimulationContextFactory.CreateEmptyContext(startingTick : ExplicitStartingTick);

      Assert.AreEqual(ExplicitStartingTick , context.CurrentTick);
    }

    [Test]
    public void CreateInitialTwoPlayerDuel_SetsUpUnitsAndGridDeterministically()
    {
      SimulationContext context = MockSimulationContextFactory.CreateInitialTwoPlayerDuel();

      // Verify Player 1 Champion State
      bool p1StateExists = context.TryGetEntityState(MockSimulationConstants.PlayerOneEntityId , out EntityState p1State);
      Assert.IsTrue(p1StateExists);
      Assert.AreEqual(SimulationConstants.DefaultInitialPlayerId , p1State.OwnerId);
      Assert.AreEqual(MockSimulationConstants.PlayerOneSector , p1State.NodeSector);
      Assert.AreEqual(MockSimulationConstants.PlayerOneNodeIndex , p1State.NodeIndex);
      Assert.AreEqual(MockSimulationConstants.DefaultUnitHealth , p1State.Health);
      Assert.AreEqual(MockSimulationConstants.DefaultUnitEnergy , p1State.Energy);

      // Verify Player 1 Grid Node
      bool p1OccupantExists = context.TryGetNodeOccupant(MockSimulationConstants.PlayerOneSector , MockSimulationConstants.PlayerOneNodeIndex , out ushort p1OccupantId);
      Assert.IsTrue(p1OccupantExists);
      Assert.AreEqual(MockSimulationConstants.PlayerOneEntityId , p1OccupantId);

      // Verify Player 2 Champion State
      bool p2StateExists = context.TryGetEntityState(MockSimulationConstants.PlayerTwoEntityId , out EntityState p2State);
      Assert.IsTrue(p2StateExists);
      Assert.AreEqual(SimulationConstants.SecondaryPlayerId , p2State.OwnerId);
      Assert.AreEqual(MockSimulationConstants.PlayerTwoSector , p2State.NodeSector);
      Assert.AreEqual(MockSimulationConstants.PlayerTwoNodeIndex , p2State.NodeIndex);
      Assert.AreEqual(MockSimulationConstants.DefaultUnitHealth , p2State.Health);
      Assert.AreEqual(MockSimulationConstants.DefaultUnitEnergy , p2State.Energy);

      // Verify Player 2 Grid Node
      bool p2OccupantExists = context.TryGetNodeOccupant(MockSimulationConstants.PlayerTwoSector , MockSimulationConstants.PlayerTwoNodeIndex , out ushort p2OccupantId);
      Assert.IsTrue(p2OccupantExists);
      Assert.AreEqual(MockSimulationConstants.PlayerTwoEntityId , p2OccupantId);
    }

    [Test]
    public void AdvanceTick_IncrementsTickDeterministically()
    {
      SimulationContext context = MockSimulationContextFactory.CreateEmptyContext();

      context.AdvanceTick();
      context.AdvanceTick();

      Assert.AreEqual(SimulationConstants.InitialTick + TwoTickSteps , context.CurrentTick);
    }

    [Test]
    public void ClearNodeOccupant_SetsOccupantToEmptyConstant()
    {
      SimulationContext context = MockSimulationContextFactory.CreateInitialTwoPlayerDuel();

      context.ClearNodeOccupant(MockSimulationConstants.PlayerOneSector , MockSimulationConstants.PlayerOneNodeIndex);

      bool hasOccupant = context.TryGetNodeOccupant(MockSimulationConstants.PlayerOneSector , MockSimulationConstants.PlayerOneNodeIndex , out ushort occupantId);

      Assert.IsFalse(hasOccupant);
      Assert.AreEqual(SimulationConstants.EmptyNodeOccupantId , occupantId);
    }

    [Test]
    public void ResetTo_CopiesScalarsAndClearsNodeGrid()
    {
      SimulationContext source = MockSimulationContextFactory.CreateInitialTwoPlayerDuel();
      SimulationContext target = MockSimulationContextFactory.CreateEmptyContext();

      target.ResetTo(source);

      Assert.AreEqual(source.CurrentTick , target.CurrentTick);
      Assert.AreEqual(source.ActivePlayerId , target.ActivePlayerId);
      Assert.AreEqual(source.TurnNumber , target.TurnNumber);

      // Ensure grid in target was wiped
      bool hasOccupant = target.TryGetNodeOccupant(MockSimulationConstants.PlayerOneSector , MockSimulationConstants.PlayerOneNodeIndex , out ushort occupantId);

      Assert.IsFalse(hasOccupant);
      Assert.AreEqual(SimulationConstants.EmptyNodeOccupantId , occupantId);
    }
  }
}