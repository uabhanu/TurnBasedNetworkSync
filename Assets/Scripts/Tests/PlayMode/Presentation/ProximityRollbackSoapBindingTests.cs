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
    private const string TestHostObjectName = "ProximityRollbackSoapTestHost";
    private const uint TestSeed = 1337u;
    private const ushort TestRttMs = 75;
    private const uint TickZero = 0u;
    private const uint LateCommandId = 0u;
    private const uint ExpectedZeroRollbacks = 0u;
    private const uint ExpectedOneRollback = 1u;
    private const uint ExpectedTickAfterRollback = 3u;
    private const int FirstCellIndex = 0;
    private const int SecondCellIndex = 2;
    private const byte LateCellIndex = 1;
    private const byte LateTileValue = 12;
    private const long ZeroAllocatedBytes = 0L;

    private GameObject _hostObject;
    private ScriptableEventInt _cellSelectedEvent;
    private ScriptableEventProximityGameState _stateUpdatedEvent;
    private ScriptableEventNetworkDiagnosticsSnapshot _diagnosticsUpdatedEvent;
    private LocalProximityBoardDriver _driver;
    private ProximityHudView _hudView;
    private VisualElement _testRoot;

    [SetUp]
    public void SetUp()
    {
      _cellSelectedEvent = ScriptableObject.CreateInstance<ScriptableEventInt>();
      _stateUpdatedEvent = ScriptableObject.CreateInstance<ScriptableEventProximityGameState>();
      _diagnosticsUpdatedEvent = ScriptableObject.CreateInstance<ScriptableEventNetworkDiagnosticsSnapshot>();

      _hostObject = new GameObject(TestHostObjectName);
      _hudView = _hostObject.AddComponent<ProximityHudView>();
      _hudView.StateUpdatedEvent = _stateUpdatedEvent;
      _hudView.DiagnosticsUpdatedEvent = _diagnosticsUpdatedEvent;

      _testRoot = new VisualElement();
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

      var lateCommand = new PlaceTileCommand { CommandId = LateCommandId , TargetTick = TickZero , PlayerId = ProximityGameState.Player1Id , CellIndex = LateCellIndex , TileValue = LateTileValue };

      long allocatedBefore = GC.GetAllocatedBytesForCurrentThread();
      bool accepted = _driver.SubmitCommand(in lateCommand);
      long allocatedBytes = GC.GetAllocatedBytesForCurrentThread() - allocatedBefore;

      Assert.That(allocatedBytes , Is.EqualTo(ZeroAllocatedBytes));
      Assert.That(accepted , Is.True);
      Assert.That(_driver.RollbackCount , Is.EqualTo(ExpectedOneRollback));
      Assert.That(_driver.CurrentState.SimulationTick , Is.EqualTo(ExpectedTickAfterRollback));
      Assert.That(_hudView.DisplayedRollbackCountText , Is.EqualTo(HudNumberTextCache.GetIntegerLabel(ExpectedOneRollback)));
      Assert.That(_hudView.DisplayedSimulationTickText , Is.EqualTo(HudNumberTextCache.GetIntegerLabel(ExpectedTickAfterRollback)));
      Assert.That(_hudView.DisplayedP1ScoreText , Is.EqualTo(HudNumberTextCache.GetIntegerLabel(_driver.CurrentState.ScoreP1)));
      Assert.That(_hudView.DisplayedP2ScoreText , Is.EqualTo(HudNumberTextCache.GetIntegerLabel(_driver.CurrentState.ScoreP2)));
    }
  }
}