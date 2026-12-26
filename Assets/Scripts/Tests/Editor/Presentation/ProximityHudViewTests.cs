namespace Tests.Editor.Presentation
{
  using NUnit.Framework;
  using Runtime.Commands;
  using Runtime.Presentation;
  using Runtime.State;
  using System;
  using UnityEngine;
  using UnityEngine.UIElements;

  [TestFixture]
  public sealed class ProximityHudViewTests
  {
    private const byte CellOne = 1;
    private const byte CellTwenty = 20;
    private const byte CellTwo = 2;
    private const byte CellZero = 0;
    private const int ExpectedOneCount = 1;
    private const int ExpectedZeroCount = 0;
    private const uint FirstCommandId = 1u;
    private const uint FourthCommandId = 4u;
    private const byte FriendlyBuffTileValue = 7;
    private const byte HighCaptureTileValue = 18;
    private const uint InitialTick = 0u;
    private const byte LowEnemyTileValue = 4;
    private const uint SecondCommandId = 2u;
    private const string TestHostObjectName = "HudViewTestHost";
    private const uint TestSeed = 1337u;
    private const uint ThirdCommandId = 3u;
    private const uint UpdatedRollbackCount = 3u;
    private const ushort UpdatedRttMs = 85;
    private const uint UpdatedTick = 12u;
    private const long ZeroAllocatedBytes = 0L;

    private GameObject _hostObject;
    private ProximityHudView _hudView;
    private VisualElement _testRoot;

    [SetUp]
    public void SetUp()
    {
      _hostObject = new(TestHostObjectName);
      _hudView = _hostObject.AddComponent<ProximityHudView>();
      _testRoot = new();
      _hudView.InitialiseHud(_testRoot);
    }

    [TearDown]
    public void TearDown()
    {
      if(_hostObject != null) { UnityEngine.Object.DestroyImmediate(_hostObject); }

      _testRoot = null;
    }

    [Test]
    public void RenderGameState_UpdatesScoresBuffsCapturesLossesAndNextTile_WithZeroHeapAllocations()
    {
      ProximityGameState state = new() { SimulationTick = InitialTick , PlayerCount = ProximityGameState.MinPlayerCount , ActivePlayerId = ProximityGameState.Player1Id , TileDealer = new(TestSeed) };
      state.DrawNextTile();
      _hudView.RenderGameState(in state);

      // P1 places 4 at cell 0
      PlaceTileCommand p1FirstMove = new() { CommandId = FirstCommandId , TargetTick = state.SimulationTick , PlayerId = ProximityGameState.Player1Id , CellIndex = CellZero , TileValue = LowEnemyTileValue };
      p1FirstMove.Execute(ref state);

      // P2 places 18 at cell 1 -> captures P1's cell 0 (P2 capture +1, P1 loss +1)
      PlaceTileCommand p2CaptureMove = new() { CommandId = SecondCommandId , TargetTick = state.SimulationTick , PlayerId = ProximityGameState.Player2Id , CellIndex = CellOne , TileValue = HighCaptureTileValue };
      p2CaptureMove.Execute(ref state);

      // P1 takes a non-adjacent turn at cell 20 so P2 legally acts next
      PlaceTileCommand p1NonAdjacentMove = new() { CommandId = ThirdCommandId , TargetTick = state.SimulationTick , PlayerId = ProximityGameState.Player1Id , CellIndex = CellTwenty , TileValue = LowEnemyTileValue };
      p1NonAdjacentMove.Execute(ref state);

      // Warm-up render
      _hudView.RenderGameState(in state);

      // P2 places 7 at cell 2 -> buffs P2's adjacent cell 1 (P2 buff up +1)
      PlaceTileCommand p2BuffMove = new() { CommandId = FourthCommandId , TargetTick = state.SimulationTick , PlayerId = ProximityGameState.Player2Id , CellIndex = CellTwo , TileValue = FriendlyBuffTileValue };
      p2BuffMove.Execute(ref state);

      long allocatedBefore = GC.GetAllocatedBytesForCurrentThread();
      _hudView.RenderGameState(in state);
      _hudView.RenderGameState(in state);
      long allocatedBytes = GC.GetAllocatedBytesForCurrentThread() - allocatedBefore;

      Assert.That(allocatedBytes , Is.EqualTo(ZeroAllocatedBytes));
      Assert.That(_hudView.DisplayedP1ScoreText , Is.EqualTo(HudNumberTextCache.GetIntegerLabel(state.ScoreP1)));
      Assert.That(_hudView.DisplayedP2ScoreText , Is.EqualTo(HudNumberTextCache.GetIntegerLabel(state.ScoreP2)));
      Assert.That(_hudView.DisplayedP2CapturesText , Is.EqualTo(HudNumberTextCache.GetIntegerLabel(ExpectedOneCount)));
      Assert.That(_hudView.DisplayedP1LossesText , Is.EqualTo(HudNumberTextCache.GetIntegerLabel(ExpectedOneCount)));
      Assert.That(_hudView.DisplayedP2BuffsText , Is.EqualTo(HudNumberTextCache.GetIntegerLabel(ExpectedOneCount)));
      Assert.That(_hudView.DisplayedP1BuffsText , Is.EqualTo(HudNumberTextCache.GetIntegerLabel(ExpectedZeroCount)));
      Assert.That(_hudView.DisplayedNextTileText , Is.EqualTo(TileValueTextCache.GetLabel(state.NextTileValue)));
    }

    [Test]
    public void RenderGameState_RollbackRestoresPreviousStats_WithZeroHeapAllocations()
    {
      ProximityGameState initialState = new() { SimulationTick = InitialTick , PlayerCount = ProximityGameState.MinPlayerCount , ActivePlayerId = ProximityGameState.Player1Id , TileDealer = new(TestSeed) };
      initialState.DrawNextTile();
      _hudView.RenderGameState(in initialState);

      ProximityGameState progressedState = initialState;
      PlaceTileCommand firstMove = new() { CommandId = FirstCommandId , TargetTick = progressedState.SimulationTick , PlayerId = ProximityGameState.Player1Id , CellIndex = CellZero , TileValue = LowEnemyTileValue };
      firstMove.Execute(ref progressedState);

      PlaceTileCommand captureMove = new() { CommandId = SecondCommandId , TargetTick = progressedState.SimulationTick , PlayerId = ProximityGameState.Player2Id , CellIndex = CellOne , TileValue = HighCaptureTileValue };
      captureMove.Execute(ref progressedState);

      _hudView.RenderGameState(in progressedState);
      Assert.That(_hudView.DisplayedP2CapturesText , Is.EqualTo(HudNumberTextCache.GetIntegerLabel(ExpectedOneCount)));
      Assert.That(_hudView.DisplayedP1LossesText , Is.EqualTo(HudNumberTextCache.GetIntegerLabel(ExpectedOneCount)));

      long allocatedBefore = GC.GetAllocatedBytesForCurrentThread();
      _hudView.RenderGameState(in initialState);
      _hudView.RenderGameState(in initialState);
      long allocatedBytes = GC.GetAllocatedBytesForCurrentThread() - allocatedBefore;

      Assert.That(allocatedBytes , Is.EqualTo(ZeroAllocatedBytes));
      Assert.That(_hudView.DisplayedP2CapturesText , Is.EqualTo(HudNumberTextCache.GetIntegerLabel(ExpectedZeroCount)));
      Assert.That(_hudView.DisplayedP1LossesText , Is.EqualTo(HudNumberTextCache.GetIntegerLabel(ExpectedZeroCount)));
      Assert.That(_hudView.DisplayedP1ScoreText , Is.EqualTo(HudNumberTextCache.GetIntegerLabel(ExpectedZeroCount)));
      Assert.That(_hudView.DisplayedP2ScoreText , Is.EqualTo(HudNumberTextCache.GetIntegerLabel(ExpectedZeroCount)));
    }

    [Test]
    public void RenderDiagnostics_UpdatesTickRttAndRollbackCount_WithZeroHeapAllocations()
    {
      NetworkDiagnosticsSnapshot initialDiagnostics = new() { SimulationTick = InitialTick , SimulatedRttMs = ExpectedZeroCount , RollbackCount = ExpectedZeroCount };
      _hudView.RenderDiagnostics(in initialDiagnostics);

      NetworkDiagnosticsSnapshot updatedDiagnostics = new() { SimulationTick = UpdatedTick , SimulatedRttMs = UpdatedRttMs , RollbackCount = UpdatedRollbackCount };

      long allocatedBefore = GC.GetAllocatedBytesForCurrentThread();
      _hudView.RenderDiagnostics(in updatedDiagnostics);
      _hudView.RenderDiagnostics(in updatedDiagnostics);
      long allocatedBytes = GC.GetAllocatedBytesForCurrentThread() - allocatedBefore;

      Assert.That(allocatedBytes , Is.EqualTo(ZeroAllocatedBytes));
      Assert.That(_hudView.DisplayedSimulationTickText , Is.EqualTo(HudNumberTextCache.GetIntegerLabel(UpdatedTick)));
      Assert.That(_hudView.DisplayedSimulatedRttText , Is.EqualTo(HudNumberTextCache.GetMillisecondsLabel(UpdatedRttMs)));
      Assert.That(_hudView.DisplayedRollbackCountText , Is.EqualTo(HudNumberTextCache.GetIntegerLabel(UpdatedRollbackCount)));
    }
  }
}