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
  public class ProximityHudViewTests
  {
    private const uint TestSeed = 1337u;
    private const uint InitialTick = 0u;
    private const uint UpdatedTick = 12u;
    private const uint UpdatedRollbackCount = 3u;
    private const ushort UpdatedRttMs = 85;
    private const uint FirstCommandId = 1u;
    private const uint SecondCommandId = 2u;
    private const uint ThirdCommandId = 3u;
    private const byte CellZero = 0;
    private const byte CellOne = 1;
    private const byte CellTwo = 2;
    private const byte LowEnemyTileValue = 4;
    private const byte HighCaptureTileValue = 18;
    private const byte FriendlyBuffTileValue = 7;
    private const int ExpectedZeroCount = 0;
    private const int ExpectedOneCount = 1;
    private const long ZeroAllocatedBytes = 0L;

    private GameObject _hostObject;
    private VisualElement _testRoot;
    private ProximityHudView _hudView;

    [SetUp]
    public void SetUp()
    {
      _hostObject = new GameObject("HudViewTestHost");
      _hudView = _hostObject.AddComponent<ProximityHudView>();
      _testRoot = new VisualElement();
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
      var state = new ProximityGameState { SimulationTick = InitialTick , ActivePlayerId = ProximityGameState.Player1Id , TileDealer = new XorShift32(TestSeed) };
      state.DrawNextTile();
      _hudView.RenderGameState(in state);

      // P1 places 4 at cell 0
      var p1FirstMove = new PlaceTileCommand { CommandId = FirstCommandId , TargetTick = state.SimulationTick , PlayerId = ProximityGameState.Player1Id , CellIndex = CellZero , TileValue = LowEnemyTileValue };
      p1FirstMove.Execute(ref state);

      // P2 places 18 at cell 1 -> captures P1's cell 0 (P2 capture +1, P1 loss +1)
      var p2CaptureMove = new PlaceTileCommand { CommandId = SecondCommandId , TargetTick = state.SimulationTick , PlayerId = ProximityGameState.Player2Id , CellIndex = CellOne , TileValue = HighCaptureTileValue };
      p2CaptureMove.Execute(ref state);

      // Warm-up render
      _hudView.RenderGameState(in state);

      // P2 places 7 at cell 2 -> buffs P2's adjacent cell 1 (P2 buff up +1)
      var p2BuffMove = new PlaceTileCommand { CommandId = ThirdCommandId , TargetTick = state.SimulationTick , PlayerId = ProximityGameState.Player2Id , CellIndex = CellTwo , TileValue = FriendlyBuffTileValue };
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
      var initialState = new ProximityGameState { SimulationTick = InitialTick , ActivePlayerId = ProximityGameState.Player1Id , TileDealer = new XorShift32(TestSeed) };
      initialState.DrawNextTile();
      _hudView.RenderGameState(in initialState);

      var progressedState = initialState;
      var firstMove = new PlaceTileCommand { CommandId = FirstCommandId , TargetTick = progressedState.SimulationTick , PlayerId = ProximityGameState.Player1Id , CellIndex = CellZero , TileValue = LowEnemyTileValue };
      firstMove.Execute(ref progressedState);

      var captureMove = new PlaceTileCommand { CommandId = SecondCommandId , TargetTick = progressedState.SimulationTick , PlayerId = ProximityGameState.Player2Id , CellIndex = CellOne , TileValue = HighCaptureTileValue };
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
      var initialDiagnostics = new NetworkDiagnosticsSnapshot { SimulationTick = InitialTick , SimulatedRttMs = ExpectedZeroCount , RollbackCount = ExpectedZeroCount };
      _hudView.RenderDiagnostics(in initialDiagnostics);

      var updatedDiagnostics = new NetworkDiagnosticsSnapshot { SimulationTick = UpdatedTick , SimulatedRttMs = UpdatedRttMs , RollbackCount = UpdatedRollbackCount };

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