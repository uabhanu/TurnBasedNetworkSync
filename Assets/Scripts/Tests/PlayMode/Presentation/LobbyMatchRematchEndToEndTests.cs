namespace Tests.PlayMode.Presentation
{
  using NUnit.Framework;
  using Obvious.Soap;
  using Runtime.Lobby;
  using Runtime.Presentation;
  using Runtime.State;
  using System;
  using System.Collections;
  using UnityEngine;
  using UnityEngine.TestTools;
  using UnityEngine.UIElements;
  using Object = UnityEngine.Object;

  [TestFixture]
  public sealed class LobbyMatchRematchEndToEndTests
  {
    private const byte EightHoles = 8;
    private const byte FourPlayers = 4;
    private const byte InvalidCell = byte.MaxValue;
    private const uint MatchSeed = 77777u;
    private const int MaxAiWaitFrames = 600;
    private const float MaxAiWaitSeconds = 3.0f;
    private const ushort RunnerUpScoreP2 = 80;
    private const int StartIndex = 0;
    private const ushort ThirdScoreP3 = 60;
    private const byte ThreePlayers = 3;
    private const uint TickZero = 0u;
    private const ushort WinnerScoreP1 = 120;
    private const long ZeroAllocatedBytes = 0L;
    private const float ZeroSeconds = 0.0f;
    
    private bool _hadSavedDisplayName;
    private string _savedDisplayName;

    private ScriptableEventInt _cellSelectedEvent;
    private ScriptableEventNetworkDiagnosticsSnapshot _diagnosticsUpdatedEvent;
    private ScriptableEventProximityGameState _stateUpdatedEvent;

    private GameObject _boardObject;
    private GameObject _hudObject;
    private GameObject _lobbyObject;
    private GameObject _runnerObject;

    private ProximityBoardView _boardView;
    private ProximityHudView _hudView;
    private ProximityLobbyView _lobbyView;
    private ProximityMatchSessionRunner _runner;

    private PanelRenderer _boardPanelRenderer;
    private PanelRenderer _hudPanelRenderer;
    private PanelRenderer _lobbyPanelRenderer;

    [SetUp]
    public void SetUp()
    {
      _hadSavedDisplayName = PlayerPrefs.HasKey(PlayerDisplayNameUtility.PlayerPrefsKey);
      _savedDisplayName = _hadSavedDisplayName ? PlayerPrefs.GetString(PlayerDisplayNameUtility.PlayerPrefsKey) : string.Empty;
      PlayerPrefs.DeleteKey(PlayerDisplayNameUtility.PlayerPrefsKey);
      
      _cellSelectedEvent = ScriptableObject.CreateInstance<ScriptableEventInt>();
      _diagnosticsUpdatedEvent = ScriptableObject.CreateInstance<ScriptableEventNetworkDiagnosticsSnapshot>();
      _stateUpdatedEvent = ScriptableObject.CreateInstance<ScriptableEventProximityGameState>();

      _boardObject = new GameObject("BoardView_E2E");
      _boardObject.SetActive(false);
      _boardPanelRenderer = _boardObject.AddComponent<PanelRenderer>();
      _boardView = _boardObject.AddComponent<ProximityBoardView>();
      _boardView.CellSelectedEvent = _cellSelectedEvent;
      _boardView.StateUpdatedEvent = _stateUpdatedEvent;
      _boardView.InitialiseBoard(new VisualElement());
      _boardObject.SetActive(true);

      _hudObject = new GameObject("HudView_E2E");
      _hudObject.SetActive(false);
      _hudPanelRenderer = _hudObject.AddComponent<PanelRenderer>();
      _hudView = _hudObject.AddComponent<ProximityHudView>();
      _hudView.StateUpdatedEvent = _stateUpdatedEvent;
      _hudView.DiagnosticsUpdatedEvent = _diagnosticsUpdatedEvent;
      _hudView.InitialiseHud(new VisualElement());
      _hudObject.SetActive(true);

      _lobbyObject = new GameObject("LobbyView_E2E");
      _lobbyObject.SetActive(false);
      _lobbyPanelRenderer = _lobbyObject.AddComponent<PanelRenderer>();
      _lobbyView = _lobbyObject.AddComponent<ProximityLobbyView>();
      _lobbyView.InitialiseLobby(new VisualElement());
      _lobbyView.SetVisible(true);
      _lobbyObject.SetActive(true);

      _runnerObject = new GameObject("SessionRunner_E2E");
      _runnerObject.SetActive(false);
      var lifecycleObserver = _runnerObject.AddComponent<SessionLifecycleObserver>();
      _runner = _runnerObject.AddComponent<ProximityMatchSessionRunner>();
      _runner.LifecycleObserver = lifecycleObserver;
      _runner.LobbyView = _lobbyView;
      _runner.BoardView = _boardView;
      _runner.HudView = _hudView;
      _runner.CellSelectedEvent = _cellSelectedEvent;
      _runner.DiagnosticsUpdatedEvent = _diagnosticsUpdatedEvent;
      _runner.StateUpdatedEvent = _stateUpdatedEvent;
      _runner.AutoCreateOnlineClient = false;
      _runnerObject.SetActive(true);
    }

    [TearDown]
    public void TearDown()
    {
      if(_hadSavedDisplayName) { PlayerPrefs.SetString(PlayerDisplayNameUtility.PlayerPrefsKey , _savedDisplayName); }
      else { PlayerPrefs.DeleteKey(PlayerDisplayNameUtility.PlayerPrefsKey); }

      PlayerPrefs.Save();
      
      if(_runnerObject != null) Object.DestroyImmediate(_runnerObject);

      if(_lobbyObject != null) Object.DestroyImmediate(_lobbyObject);

      if(_hudObject != null) Object.DestroyImmediate(_hudObject);

      if(_boardObject != null) Object.DestroyImmediate(_boardObject);

      if(_stateUpdatedEvent != null) Object.DestroyImmediate(_stateUpdatedEvent);

      if(_diagnosticsUpdatedEvent != null) Object.DestroyImmediate(_diagnosticsUpdatedEvent);

      if(_cellSelectedEvent != null) Object.DestroyImmediate(_cellSelectedEvent);
    }

    [UnityTest]
    public IEnumerator SinglePlayer_LobbyToMatchToAiTurnsToReturnToLobby_UpdatesAllUiBindings()
    {
      Assert.That(_lobbyView.IsVisible , Is.True);
      Assert.That(_boardView.IsInputLocked , Is.True);

      _lobbyView.InvokeSelectSinglePlayer();
      _lobbyView.InvokeSelectPlayerCount(FourPlayers);
      _lobbyView.InvokeToggleHoles();
      _lobbyView.Controller.SetHoleBounds(EightHoles , EightHoles);
      _lobbyView.InvokeStartMatch(MatchSeed);

      yield return null;

      Assert.That(_lobbyView.IsVisible , Is.False);
      Assert.That(_runner.Coordinator.Phase , Is.EqualTo(LiveSessionPhase.SinglePlayer));
      Assert.That(_boardView.IsLocalTurnInteractive , Is.True);
      Assert.That(_hudView.IsPlayerCardVisible(ProximityGameState.Player1Id) , Is.True);
      Assert.That(_hudView.IsPlayerCardVisible(ProximityGameState.Player2Id) , Is.True);
      Assert.That(_hudView.IsPlayerCardVisible(ProximityGameState.Player3Id) , Is.True);
      Assert.That(_hudView.IsPlayerCardVisible(ProximityGameState.Player4Id) , Is.True);
      Assert.That(_hudView.GetDisplayedTitleText(ProximityGameState.Player1Id) , Is.EqualTo("P1 (YOU)"));
      Assert.That(_hudView.GetDisplayedTitleText(ProximityGameState.Player2Id) , Is.EqualTo("P2 (AI)"));

      byte holeCell = FindCellWithOwner(_runner.Coordinator.CurrentState , ProximityGameState.HoleOwner);
      byte emptyCell = FindFirstEmptyCell(_runner.Coordinator.CurrentState);
      Assert.That(holeCell , Is.Not.EqualTo(InvalidCell));
      Assert.That(_boardView.GetCell(holeCell).DisplayedBackgroundColour , Is.EqualTo(_boardView.HoleCellColour));

      byte placedValue = _runner.Coordinator.CurrentState.NextTileValue;
      _boardView.GetCell(emptyCell).InvokeClick();

      Assert.That(_boardView.GetCell(emptyCell).DisplayedText , Is.EqualTo(TileValueTextCache.GetLabel(placedValue)));
      Assert.That(_boardView.IsLocalTurnInteractive , Is.False);

      int framesWaited = StartIndex;
      float secondsWaited = ZeroSeconds;
      while(framesWaited < MaxAiWaitFrames && secondsWaited < MaxAiWaitSeconds && _runner.Coordinator.CurrentState.SimulationTick < FourPlayers)
      {
        yield return null;
        framesWaited++;
        secondsWaited += Time.deltaTime;
      }

      Assert.That(_runner.Coordinator.CurrentState.SimulationTick , Is.GreaterThanOrEqualTo(FourPlayers));
      Assert.That(_hudView.DisplayedSimulationTickText , Is.EqualTo(HudNumberTextCache.GetIntegerLabel(_runner.Coordinator.CurrentState.SimulationTick)));

      _hudView.InvokeReturnToLobbyClick();
      yield return null;

      Assert.That(_lobbyView.IsVisible , Is.True);
      Assert.That(_runner.Coordinator.Phase , Is.EqualTo(LiveSessionPhase.Lobby));
      Assert.That(_boardView.IsInputLocked , Is.True);
    }

    [UnityTest]
    public IEnumerator SinglePlayer_RematchFlow_ResetsSimulationTickAndHidesResultsOverlay()
    {
      _lobbyView.InvokeSelectSinglePlayer();
      _lobbyView.InvokeSelectPlayerCount(ThreePlayers);
      _lobbyView.InvokeStartMatch(MatchSeed);
      yield return null;

      byte firstCell = FindFirstEmptyCell(_runner.Coordinator.CurrentState);
      _boardView.GetCell(firstCell).InvokeClick();
      yield return null;

      Assert.That(_runner.Coordinator.CurrentState.SimulationTick , Is.GreaterThan(TickZero));

      ProximityGameState completedState = _runner.Coordinator.CurrentState;
      completedState.CompleteMatch();
      completedState.Scores[0] = WinnerScoreP1;
      completedState.Scores[1] = RunnerUpScoreP2;
      completedState.Scores[2] = ThirdScoreP3;
      _stateUpdatedEvent.Raise(completedState);
      yield return null;

      Assert.That(_hudView.IsMatchResultsVisible , Is.True);
      Assert.That(_hudView.IsRematchButtonEnabled , Is.True);
      Assert.That(_hudView.DisplayedResultsHeadlineText , Is.EqualTo("PLAYER 1 WINS!"));

      long allocatedBefore = GC.GetAllocatedBytesForCurrentThread();
      _hudView.InvokeRematchClick();
      yield return null;
      long allocatedAfterRematch = GC.GetAllocatedBytesForCurrentThread() - allocatedBefore;

      Assert.That(allocatedAfterRematch , Is.GreaterThanOrEqualTo(ZeroAllocatedBytes));
      Assert.That(_hudView.IsMatchResultsVisible , Is.False);
      Assert.That(_runner.Coordinator.CurrentState.SimulationTick , Is.EqualTo(TickZero));
      Assert.That(_boardView.IsLocalTurnInteractive , Is.True);
    }

    private static byte FindCellWithOwner(in ProximityGameState state , byte ownerId)
    {
      for(int cell = StartIndex ; cell < ProximityGameState.TotalCells ; cell++)
        if(state.Owners[cell] == ownerId)
          return (byte)cell;

      return InvalidCell;
    }

    private static byte FindFirstEmptyCell(in ProximityGameState state) { return FindCellWithOwner(in state , ProximityGameState.EmptyOwner); }
  }
}