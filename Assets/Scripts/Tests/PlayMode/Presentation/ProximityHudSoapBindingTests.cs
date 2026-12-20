namespace Tests.PlayMode.Presentation
{
  using NUnit.Framework;
  using Obvious.Soap;
  using Runtime.Presentation;
  using Runtime.State;
  using System;
  using UnityEngine;
  using UnityEngine.UIElements;

  [TestFixture]
  public sealed class ProximityHudSoapBindingTests
  {
    private const uint ExpectedInitialTick = 0u;
    private const uint ExpectedTickAfterTwoMoves = 2u;
    private const int MeasuredCellIndex = 11;
    private const string TestHostObjectName = "ProximityHudSoapTestHost";
    private const ushort TestRttMs = 60;
    private const uint TestSeed = 1337u;
    private const int WarmUpCellIndex = 10;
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
    public void Initialize_RaisesStateAndDiagnosticsSoapEvents_AndUpdatesHudView()
    {
      _driver.Initialize(TestSeed);

      Assert.That(_hudView.DisplayedNextTileText , Is.EqualTo(TileValueTextCache.GetLabel(_driver.CurrentState.NextTileValue)));
      Assert.That(_hudView.DisplayedSimulationTickText , Is.EqualTo(HudNumberTextCache.GetIntegerLabel(ExpectedInitialTick)));
      Assert.That(_hudView.DisplayedSimulatedRttText , Is.EqualTo(HudNumberTextCache.GetMillisecondsLabel(TestRttMs)));
    }

    [Test]
    public void CellSelectedSoapEvent_UpdatesHudStatsAndDiagnostics_WithZeroHeapAllocations()
    {
      _driver.Initialize(TestSeed);

      // Warm-up move via SOAP
      _cellSelectedEvent.Raise(WarmUpCellIndex);

      long allocatedBefore = GC.GetAllocatedBytesForCurrentThread();
      _cellSelectedEvent.Raise(MeasuredCellIndex);
      long allocatedBytes = GC.GetAllocatedBytesForCurrentThread() - allocatedBefore;

      Assert.That(allocatedBytes , Is.EqualTo(ZeroAllocatedBytes));
      Assert.That(_hudView.DisplayedP1ScoreText , Is.EqualTo(HudNumberTextCache.GetIntegerLabel(_driver.CurrentState.ScoreP1)));
      Assert.That(_hudView.DisplayedP2ScoreText , Is.EqualTo(HudNumberTextCache.GetIntegerLabel(_driver.CurrentState.ScoreP2)));
      Assert.That(_hudView.DisplayedSimulationTickText , Is.EqualTo(HudNumberTextCache.GetIntegerLabel(ExpectedTickAfterTwoMoves)));
      Assert.That(_hudView.DisplayedSimulatedRttText , Is.EqualTo(HudNumberTextCache.GetMillisecondsLabel(TestRttMs)));
    }
  }
}