namespace Runtime.Presentation
{
  using Lobby;
  using Obvious.Soap;
  using State;
  using System;
  using Transport;
  using UnityEngine;

  public sealed class ProximityMatchSessionRunner : MonoBehaviour
  {
    private const int MinCellIndex = 0;
    private const int SeedTicksShift = 32;
    private const int StartIndex = 0;
    private const byte UnrestrictedSeatId = 0;
    private const ushort ZeroRttMs = 0;

    private readonly string[] _seatDisplayNamesBuffer = new string[ProximityGameState.MaxPlayerCount];

    private LiveMatchSessionCoordinator _coordinator;
    private bool _isBound;
    private Func<IWebSocketClient> _socketClientFactory;

    [Header("Scene References")]
    [SerializeField] private ProximityLobbyView lobbyView;
    [SerializeField] private ProximityBoardView boardView;
    [SerializeField] private ProximityHudView hudView;
    [SerializeField] private SessionLifecycleObserver lifecycleObserver;

    [Header("SOAP Event Channels")]
    [SerializeField] private ScriptableEventInt cellSelectedEvent;
    [SerializeField] private ScriptableEventNetworkDiagnosticsSnapshot diagnosticsUpdatedEvent;
    [SerializeField] private ScriptableEventProximityGameState stateUpdatedEvent;

    [Header("Session Tuning")]
    [SerializeField] private float aiTurnDelaySeconds = LiveMatchSessionCoordinator.DefaultAiTurnDelaySeconds;
    [SerializeField] private uint stateDigestIntervalTicks = LiveMatchSessionCoordinator.DefaultDigestIntervalTicks;
    [SerializeField] private ushort simulatedRttMs = ZeroRttMs;
    [SerializeField] private bool autoCreateOnlineClient = true;

    public LiveMatchSessionCoordinator Coordinator => _coordinator;
    public ProximityLobbyView LobbyView{get => lobbyView; set => lobbyView = value;}
    public ProximityBoardView BoardView{get => boardView; set => boardView = value;}
    public ProximityHudView HudView{get => hudView; set => hudView = value;}
    public SessionLifecycleObserver LifecycleObserver{get => lifecycleObserver; set => lifecycleObserver = value;}
    public ScriptableEventInt CellSelectedEvent{get => cellSelectedEvent; set => cellSelectedEvent = value;}
    public ScriptableEventProximityGameState StateUpdatedEvent{get => stateUpdatedEvent; set => stateUpdatedEvent = value;}
    public ScriptableEventNetworkDiagnosticsSnapshot DiagnosticsUpdatedEvent{get => diagnosticsUpdatedEvent; set => diagnosticsUpdatedEvent = value;}
    public bool AutoCreateOnlineClient{get => autoCreateOnlineClient; set => autoCreateOnlineClient = value;}

    private void Awake()
    {
      if(lifecycleObserver == null) { lifecycleObserver = GetComponent<SessionLifecycleObserver>(); }

      EnsureCoordinator();
    }

    private void OnEnable()
    {
      EnsureCoordinator();
      BindRuntimeChannels();
    }

    private void OnDisable() => UnbindRuntimeChannels();

    private void Update()
    {
      if(_coordinator == null || !_coordinator.IsMatchActive) { return; }

      bool observerDrivesReconnect = lifecycleObserver != null && lifecycleObserver.isActiveAndEnabled;
      _coordinator.Tick(Time.deltaTime , driveReconnectController : !observerDrivesReconnect);
    }

    private void OnDestroy()
    {
      UnbindRuntimeChannels();
      _coordinator?.Dispose();
      _coordinator = null;
    }

    public void SetWebSocketClientFactory(Func<IWebSocketClient> factory) => _socketClientFactory = factory;

    public void BindLobbyClient(RoomLobbyClient lobbyClient)
    {
      EnsureCoordinator();

      if(lobbyView != null && lobbyView.Controller != null) { lobbyView.Controller.BindLobbyClient(lobbyClient); }
    }

    public void BindRuntimeChannels()
    {
      EnsureCoordinator();

      if(_isBound) { return; }

      if(cellSelectedEvent != null) { cellSelectedEvent.OnRaised += HandleCellSelected; }

      if(boardView != null) { boardView.OnLocalHoverChanged += HandleLocalHoverChanged; }

      _coordinator.OnStateChanged += HandleStateChanged;
      _coordinator.OnDiagnosticsChanged += HandleDiagnosticsChanged;
      _coordinator.OnLifecycleStateChanged += HandleLifecycleStateChanged;
      _coordinator.OnRemoteHoverChanged += HandleRemoteHoverChanged;
      _coordinator.OnSessionStarted += HandleSessionStarted;
      _coordinator.OnSessionEnded += HandleSessionEnded;

      if(hudView != null)
      {
        hudView.OnRematchRequested += HandleRematchRequested;
        hudView.OnReturnToLobbyRequested += ReturnToLobby;
      }

      if(lobbyView != null && lobbyView.Controller != null)
      {
        if(autoCreateOnlineClient && lobbyView.Controller.LobbyClient == null) { lobbyView.Controller.BindLobbyClient(CreateFreshLobbyClient()); }

        _coordinator.BindLobbyController(lobbyView.Controller , lifecycleObserver);
      }

      if(!_coordinator.IsMatchActive) { boardView?.SetInputLocked(true); }

      _isBound = true;
    }

    public bool TryRematch(uint? seedOverride = null)
    {
      EnsureCoordinator();
      uint matchSeed = seedOverride ?? GenerateRuntimeSeed();
      return _coordinator.TryRematchSinglePlayer(matchSeed);
    }

    public void ReturnToLobby()
    {
      EnsureCoordinator();

      _coordinator.EndSession(disposeTransport : true);

      if(lobbyView != null && lobbyView.Controller != null)
      {
        if(autoCreateOnlineClient || _socketClientFactory != null) { lobbyView.Controller.BindLobbyClient(CreateFreshLobbyClient()); }

        lobbyView.SetVisible(true);
      }
    }

    private void EnsureCoordinator()
    {
      if(_coordinator != null) { return; }

      _coordinator = new(aiTurnDelaySeconds , stateDigestIntervalTicks) { SimulatedRttMs = simulatedRttMs };
      _coordinator.SetLifecycleObserver(lifecycleObserver);
    }

    private void UnbindRuntimeChannels()
    {
      if(!_isBound) { return; }

      if(cellSelectedEvent != null) { cellSelectedEvent.OnRaised -= HandleCellSelected; }

      if(boardView != null) { boardView.OnLocalHoverChanged -= HandleLocalHoverChanged; }

      if(hudView != null)
      {
        hudView.OnRematchRequested -= HandleRematchRequested;
        hudView.OnReturnToLobbyRequested -= ReturnToLobby;
      }

      if(_coordinator != null)
      {
        _coordinator.UnbindLobbyController();
        _coordinator.OnStateChanged -= HandleStateChanged;
        _coordinator.OnDiagnosticsChanged -= HandleDiagnosticsChanged;
        _coordinator.OnLifecycleStateChanged -= HandleLifecycleStateChanged;
        _coordinator.OnRemoteHoverChanged -= HandleRemoteHoverChanged;
        _coordinator.OnSessionStarted -= HandleSessionStarted;
        _coordinator.OnSessionEnded -= HandleSessionEnded;
      }

      _isBound = false;
    }

    private RoomLobbyClient CreateFreshLobbyClient()
    {
      IWebSocketClient socketClient = _socketClientFactory != null ? _socketClientFactory() : WebSocketClientFactory.Create();
      return new(socketClient);
    }

    private void HandleCellSelected(int cellIndex)
    {
      if(_coordinator == null || cellIndex < MinCellIndex || cellIndex >= ProximityGameState.TotalCells) { return; }

      _coordinator.TrySubmitLocalMove((byte)cellIndex);
    }

    private void HandleLocalHoverChanged(int cellIndex)
    {
      if(_coordinator == null) { return; }

      if(cellIndex < MinCellIndex || cellIndex >= ProximityGameState.TotalCells)
      {
        _coordinator.TryClearLocalHoverPreview();
        return;
      }

      _coordinator.TrySubmitLocalHoverPreview((byte)cellIndex);
    }

    private void HandleRemoteHoverChanged(byte playerId , int cellIndex) => boardView?.SetRemoteHoverPreview(playerId , cellIndex);

    private void HandleStateChanged(ProximityGameState state) => stateUpdatedEvent?.Raise(state);

    private void HandleDiagnosticsChanged(NetworkDiagnosticsSnapshot diagnostics) => diagnosticsUpdatedEvent?.Raise(diagnostics);

    private void HandleLifecycleStateChanged(SessionLifecycleState lifecycleState)
    {
      hudView?.SetLifecycleBanner(lifecycleState);

      if(lifecycleState != SessionLifecycleState.Active) { boardView?.ClearRemoteHoverPreview(); }

      if(_coordinator != null && _coordinator.IsOnlineSession) { boardView?.SetInputLocked(lifecycleState != SessionLifecycleState.Active); }
    }

    private void HandleSessionStarted(LiveSessionPhase phase)
    {
      lobbyView?.SetVisible(false);

      if(boardView != null)
      {
        boardView.ClearRemoteHoverPreview();
        boardView.SetLocalControlledSeat(_coordinator.LocalPlayerId);
        boardView.SetInputLocked(phase == LiveSessionPhase.Online && _coordinator.LifecycleState != SessionLifecycleState.Active);
      }

      if(hudView != null)
      {
        byte aiMask = _coordinator.Session != null ? _coordinator.Session.AiSeatMask : SeatMaskUtility.EmptyMask;
        PopulateSeatDisplayNames();
        hudView.SetSeatContext(_coordinator.LocalPlayerId , aiMask , _seatDisplayNamesBuffer);
        hudView.SetRematchAvailable(phase == LiveSessionPhase.SinglePlayer);
        hudView.SetLifecycleBanner(_coordinator.LifecycleState);
        hudView.HideMatchResults();
      }
    }

    private void HandleSessionEnded()
    {
      if(boardView != null)
      {
        boardView.ClearRemoteHoverPreview();
        boardView.SetLocalControlledSeat(UnrestrictedSeatId);
        boardView.SetInputLocked(true);
      }

      if(hudView != null)
      {
        hudView.SetLifecycleBanner(SessionLifecycleState.Inactive);
        hudView.HideMatchResults();
      }

      lobbyView?.SetVisible(true);
    }

    private void HandleRematchRequested() => TryRematch();

    private void PopulateSeatDisplayNames()
    {
      if(lobbyView != null && lobbyView.Controller != null)
      {
        lobbyView.Controller.CopyResolvedSeatDisplayNames(_seatDisplayNamesBuffer);
        return;
      }

      for(int i = StartIndex ; i < _seatDisplayNamesBuffer.Length ; i++) { _seatDisplayNamesBuffer[i] = string.Empty; }
    }

    private static uint GenerateRuntimeSeed()
    {
      long ticks = DateTime.UtcNow.Ticks;
      uint mixed = (uint)(ticks ^ (ticks >> SeedTicksShift));
      return mixed == 0u ? 1u : mixed;
    }
  }
}