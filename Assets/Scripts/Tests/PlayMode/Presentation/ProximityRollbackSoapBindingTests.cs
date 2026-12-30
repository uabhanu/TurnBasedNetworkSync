namespace Tests.PlayMode.Presentation
{
  using NUnit.Framework;
  using Obvious.Soap;
  using Runtime.Commands;
  using Runtime.Presentation;
  using Runtime.State;
  using System;
  using UnityEngine;
  using UnityEngine.UIElements;

  [TestFixture]
  public sealed class ProximityRollbackSoapBindingTests
  {
    private const byte CaptureMargin = 1;
    private const uint ExpectedOneRollback = 1u;
    private const uint ExpectedTickAfterRollback = 2u;
    private const uint ExpectedZeroRollbacks = 0u;
    private const int FirstCellIndex = 0;
    private const byte LateCellIndex = 1;
    private const uint LateCommandId = 0u;
    private const int SecondCellIndex = 2;
    private const string TestHostObjectName = "ProximityRollbackSoapTestHost";
    private const ushort TestRttMs = 75;
    private const uint TestSeed = 1337u;
    private const uint TickZero = 0u;
    private const long ZeroAllocatedBytes = 0L;

    private ScriptableEventInt _cellSelectedEvent;
    private ScriptableEventNetworkDiagnosticsSnapshot _diagnosticsUpdatedEvent;
    private LocalProximityBoardDriver _driver;
    private GameObject _hostObject;
    private ProximityHudView _hudView;
    private ScriptableEventProximityGameState _stateUpdatedEvent;
    private VisualElement _testRoot;

    [SetUp]
    public void SetUp()
    {
      _cellSelectedEvent = ScriptableObject.CreateInstance<ScriptableEventInt>();
      _stateUpdatedEvent = ScriptableObject.CreateInstance<ScriptableEventProximityGameState>();
      _diagnosticsUpdatedEvent = ScriptableObject.CreateInstance<ScriptableEventNetworkDiagnosticsSnapshot>();

      _hostObject = new(TestHostObjectName);
      _hudView = _hostObject.AddComponent<ProximityHudView>();
      _hudView.StateUpdatedEvent = _stateUpdatedEvent;
      _hudView.DiagnosticsUpdatedEvent = _diagnosticsUpdatedEvent;

      _testRoot = new();
      _hudView.InitialiseHud(_testRoot);
      _hudView.BindPresenter();

      _driver = _hostObject.AddComponent<LocalProximityBoardDriver>();
      _driver.CellSelectedEvent = _cellSelectedEvent;
      _driver.StateUpdatedEvent = _stateUpdatedEvent;
      _driver.DiagnosticsUpdatedEvent = _diagnosticsUpdatedEvent;
      _driver.SimulatedRttMs = TestRttMs;
    }

    [TearDown]
    public void TearDown()
    {
      if(_hostObject != null) { UnityEngine.Object.DestroyImmediate(_hostObject); }

      if(_cellSelectedEvent != null) { UnityEngine.Object.DestroyImmediate(_cellSelectedEvent); }

      if(_stateUpdatedEvent != null) { UnityEngine.Object.DestroyImmediate(_stateUpdatedEvent); }

      if(_diagnosticsUpdatedEvent != null) { UnityEngine.Object.DestroyImmediate(_diagnosticsUpdatedEvent); }

      _testRoot = null;
    }

    [Test]
    public void InOrderMoves_KeepRollbackCountAtZeroOnHud()
    {
      _driver.Initialize(TestSeed);
      _cellSelectedEvent.Raise(FirstCellIndex);
      _cellSelectedEvent.Raise(SecondCellIndex);

      Assert.That(_driver.RollbackCount , Is.EqualTo(ExpectedZeroRollbacks));
      Assert.That(_hudView.DisplayedRollbackCountText , Is.EqualTo(HudNumberTextCache.GetIntegerLabel(ExpectedZeroRollbacks)));
    }

    [Test]
    public void LateCommandSubmission_ReconcilesStateAndUpdatesHudRollbackCount_WithZeroHeapAllocations()
    {
      _driver.Initialize(TestSeed);

      // Warm up normal moves via SOAP
      _cellSelectedEvent.Raise(FirstCellIndex);
      _cellSelectedEvent.Raise(SecondCellIndex);

      byte p2TileValue = _driver.CurrentState.Values[SecondCellIndex];
      byte lateTileValue = p2TileValue > ProximityGameState.MinTileValue ? (byte)(p2TileValue - CaptureMargin) : ProximityGameState.MinTileValue;
      byte expectedLateCellOwner = p2TileValue > lateTileValue ? ProximityGameState.Player2Id : ProximityGameState.Player1Id;

      PlaceTileCommand lateCommand = new() { CommandId = LateCommandId , TargetTick = TickZero , PlayerId = ProximityGameState.Player1Id , CellIndex = LateCellIndex , TileValue = lateTileValue };

      long allocatedBefore = GC.GetAllocatedBytesForCurrentThread();
      bool accepted = _driver.SubmitCommand(in lateCommand);
      long allocatedBytes = GC.GetAllocatedBytesForCurrentThread() - allocatedBefore;

      Assert.That(allocatedBytes , Is.EqualTo(ZeroAllocatedBytes));
      Assert.That(accepted , Is.True);
      Assert.That(_driver.RollbackCount , Is.EqualTo(ExpectedOneRollback));
      Assert.That(_driver.CurrentState.SimulationTick , Is.EqualTo(ExpectedTickAfterRollback));
      Assert.That(_driver.CurrentState.Owners[LateCellIndex] , Is.EqualTo(expectedLateCellOwner));
      Assert.That(_driver.CurrentState.Owners[FirstCellIndex] , Is.EqualTo(ProximityGameState.EmptyOwner));
      Assert.That(_hudView.DisplayedRollbackCountText , Is.EqualTo(HudNumberTextCache.GetIntegerLabel(ExpectedOneRollback)));
      Assert.That(_hudView.DisplayedSimulationTickText , Is.EqualTo(HudNumberTextCache.GetIntegerLabel(ExpectedTickAfterRollback)));
      Assert.That(_hudView.DisplayedP1ScoreText , Is.EqualTo(HudNumberTextCache.GetIntegerLabel(_driver.CurrentState.ScoreP1)));
      Assert.That(_hudView.DisplayedP2ScoreText , Is.EqualTo(HudNumberTextCache.GetIntegerLabel(_driver.CurrentState.ScoreP2)));
    }
  }
}