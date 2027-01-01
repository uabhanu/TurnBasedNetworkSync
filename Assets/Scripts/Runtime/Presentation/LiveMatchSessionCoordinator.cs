namespace Runtime.Presentation
{
  using Lobby;
  using Simulation;
  using State;
  using System;
  using Transport;

  public sealed class LiveMatchSessionCoordinator : IDisposable
  {
    public const float DefaultAiTurnDelaySeconds = 0.45f;
    public const uint DefaultDigestIntervalTicks = 1u;
    public const int NoHoveredCellIndex = -1;

    private const byte UnassignedSeatId = 0;
    private const uint ZeroCount = 0u;
    private const ulong ZeroHash = 0ul;
    private const ushort ZeroRttMs = 0;
    private const float ZeroSeconds = 0.0f;

    private readonly float _aiTurnDelaySeconds;
    private readonly uint _digestIntervalTicks;
    private readonly ReconnectPolicy? _reconnectPolicy;

    private string _activeRoomCode = string.Empty;
    private MatchSetupConfig _activeConfig;
    private MatchHandshakePacket _activeHandshake;
    private LobbySetupController _boundLobbyController;
    private SessionLifecycleObserver _boundLifecycleObserver;
    private bool _hasBroadcastInitialState;
    private byte _hostPlayerId;
    private SessionLifecycleState _lastBroadcastLifecycleState;
    private int _lastBroadcastRemoteHoverCellIndex = NoHoveredCellIndex;
    private byte _lastBroadcastRemoteHoverPlayerId = UnassignedSeatId;
    private uint _lastBroadcastRollbackCount;
    private ulong _lastBroadcastStateHash;
    private uint _lastBroadcastTick;
    private byte _localPlayerId;
    private LiveSessionPhase _phase;
    private MatchReconnectController _reconnectController;
    private string _relayBaseUrl = string.Empty;
    private ProximityPeerSession _session;
    private ushort _simulatedRttMs = ZeroRttMs;
    private WebSocketNetworkTransport _transport;

    public event Action<NetworkDiagnosticsSnapshot> OnDiagnosticsChanged;
    public event Action<SessionLifecycleState> OnLifecycleStateChanged;
    public event Action<byte , int> OnRemoteHoverChanged;
    public event Action OnSessionEnded;
    public event Action<LiveSessionPhase> OnSessionStarted;
    public event Action<ProximityGameState> OnStateChanged;

    public LiveSessionPhase Phase => _phase;
    public ProximityPeerSession Session => _session;
    public WebSocketNetworkTransport Transport => _transport;
    public MatchReconnectController ReconnectController => _reconnectController;
    public MatchSetupConfig ActiveConfig => _activeConfig;
    public MatchHandshakePacket ActiveHandshake => _activeHandshake;
    public byte LocalPlayerId => _localPlayerId;
    public byte HostPlayerId => _hostPlayerId;
    public string ActiveRoomCode => _activeRoomCode;
    public string RelayBaseUrl => _relayBaseUrl;
    public bool IsMatchActive => _phase != LiveSessionPhase.Lobby && _session != null;
    public bool IsOnlineSession => _phase == LiveSessionPhase.Online && _session != null;
    public bool IsLocalHost => IsMatchActive && _localPlayerId == _hostPlayerId;
    public SessionLifecycleState LifecycleState => _reconnectController != null ? _reconnectController.State : SessionLifecycleState.Inactive;
    public ProximityGameState CurrentState => _session != null ? _session.CurrentState : default;
    public ulong CurrentStateHash => _session != null ? _session.CurrentStateHash : ZeroHash;
    public uint RollbackCount => _session != null ? _session.Reconciler.RollbackCount : ZeroCount;

    public ushort SimulatedRttMs
    {
      get => _simulatedRttMs;
      set
      {
        if(_simulatedRttMs == value) { return; }

        _simulatedRttMs = value;
        if(IsMatchActive) { BroadcastDiagnostics(); }
      }
    }

    public bool CanLocalPlayerAct
    {
      get
      {
        if(!IsMatchActive) { return false; }

        if(_phase == LiveSessionPhase.Online && (_reconnectController == null || !_reconnectController.IsReadyForGameplay)) { return false; }

        ProximityGameState state = _session.CurrentState;
        if(state.MatchPhase == MatchPhase.Completed) { return false; }

        return state.ActivePlayerId == _localPlayerId && !_session.IsAiSeat(_localPlayerId);
      }
    }

    public LiveMatchSessionCoordinator(float aiTurnDelaySeconds = DefaultAiTurnDelaySeconds , uint digestIntervalTicks = DefaultDigestIntervalTicks , ReconnectPolicy? reconnectPolicy = null)
    {
      _aiTurnDelaySeconds = aiTurnDelaySeconds < ZeroSeconds ? ZeroSeconds : aiTurnDelaySeconds;
      _digestIntervalTicks = digestIntervalTicks == ZeroCount ? DefaultDigestIntervalTicks : digestIntervalTicks;
      _reconnectPolicy = reconnectPolicy;
      _phase = LiveSessionPhase.Lobby;
      _lastBroadcastLifecycleState = SessionLifecycleState.Inactive;
    }

    public void BindLobbyController(LobbySetupController lobbyController , SessionLifecycleObserver lifecycleObserver = null)
    {
      UnbindLobbyController();

      _boundLobbyController = lobbyController;
      _boundLifecycleObserver = lifecycleObserver;

      if(_boundLobbyController == null) { return; }

      _boundLobbyController.OnSinglePlayerStartRequested += HandleSinglePlayerStartRequested;
      _boundLobbyController.OnOnlineMatchReadyForHandoff += HandleOnlineMatchReadyForHandoff;
    }

    public void UnbindLobbyController()
    {
      if(_boundLobbyController == null) { return; }

      _boundLobbyController.OnSinglePlayerStartRequested -= HandleSinglePlayerStartRequested;
      _boundLobbyController.OnOnlineMatchReadyForHandoff -= HandleOnlineMatchReadyForHandoff;
      _boundLobbyController = null;
    }

    public void SetLifecycleObserver(SessionLifecycleObserver lifecycleObserver)
    {
      if(_boundLifecycleObserver == lifecycleObserver) { return; }

      _boundLifecycleObserver?.Unbind();
      _boundLifecycleObserver = lifecycleObserver;

      if(_boundLifecycleObserver != null && _reconnectController != null) { _boundLifecycleObserver.Bind(_reconnectController); }
    }

    public void StartSinglePlayerMatch(MatchSetupConfig config , uint matchSeed)
    {
      EndSessionInternal(disposeTransport : true , notifyEnded : false);

      MatchSetupConfig cleanConfig = config.Sanitised();
      cleanConfig.Mode = MatchPlayMode.SinglePlayer;
      cleanConfig.FillEmptySeatsWithAi = true;

      _session = new(new ProximityRollbackReconciler() , aiTurnDelaySeconds : _aiTurnDelaySeconds);
      _session.StartSinglePlayerMatch(matchSeed , cleanConfig.PlayerCount , ProximityGameState.UnlimitedTileBudget , cleanConfig.ToMatchRulesConfig());

      _activeConfig = cleanConfig;
      _activeHandshake = default;
      _localPlayerId = ProximityGameState.Player1Id;
      _hostPlayerId = ProximityGameState.Player1Id;
      _activeRoomCode = string.Empty;
      _relayBaseUrl = string.Empty;
      _phase = LiveSessionPhase.SinglePlayer;
      _hasBroadcastInitialState = false;
      _lastBroadcastLifecycleState = SessionLifecycleState.Inactive;
      _lastBroadcastRemoteHoverPlayerId = UnassignedSeatId;
      _lastBroadcastRemoteHoverCellIndex = NoHoveredCellIndex;

      OnSessionStarted?.Invoke(_phase);
      BroadcastStateAndDiagnostics(force : true);
    }

    public bool TryCompleteOnlineHandoff(RoomLobbyClient lobbyClient , MatchHandshakePacket handshake , MatchSetupConfig config , string relayBaseUrl , ReadOnlySpan<char> roomCode , SessionLifecycleObserver lifecycleObserver = null)
    {
      if(lobbyClient == null || lobbyClient.SocketClient == null) { return false; }

      if(handshake.AssignedPlayerId < ProximityGameState.Player1Id || handshake.AssignedPlayerId > ProximityGameState.MaxPlayerCount) { return false; }

      if(handshake.HostPlayerId < ProximityGameState.Player1Id || handshake.HostPlayerId > ProximityGameState.MaxPlayerCount) { return false; }

      if(!RoomInviteUriUtility.TryBuildRelayWebSocketUri(relayBaseUrl , roomCode , out _)) { return false; }

      if(!lobbyClient.TryCreateMatchTransport(out WebSocketNetworkTransport transport)) { return false; }

      EndSessionInternal(disposeTransport : true , notifyEnded : false);

      if(lifecycleObserver != null) { _boundLifecycleObserver = lifecycleObserver; }

      ProximityPeerSession session = new(new ProximityRollbackReconciler() , transport , handshake.HostPlayerId , _digestIntervalTicks , _aiTurnDelaySeconds);
      MatchRulesConfig rules = MatchRulesConfig.FromHandshake(handshake.RuleFlags , handshake.MinHoleCount , handshake.MaxHoleCount);

      if(handshake.AssignedPlayerId == handshake.HostPlayerId) { session.StartHostMatch(handshake.MatchSeed , handshake.PlayerCount , handshake.TileBudget , rules , handshake.AiSeatMask); }
      else { session.Poll(); }

      MatchReconnectController reconnectController = new(lobbyClient.SocketClient , transport , session , relayBaseUrl , roomCode , handshake.AssignedPlayerId , handshake.HostPlayerId , _reconnectPolicy);
      reconnectController.Activate();

      _transport = transport;
      _session = session;
      _reconnectController = reconnectController;
      _activeHandshake = handshake;
      _activeConfig = config.Sanitised();
      _activeConfig.Mode = MatchPlayMode.OnlineMultiplayer;
      _activeConfig.PlayerCount = handshake.PlayerCount;
      _localPlayerId = handshake.AssignedPlayerId;
      _hostPlayerId = handshake.HostPlayerId;
      _relayBaseUrl = relayBaseUrl;
      _activeRoomCode = new string(roomCode);
      _phase = LiveSessionPhase.Online;
      _hasBroadcastInitialState = false;
      _lastBroadcastLifecycleState = reconnectController.State;
      _lastBroadcastRemoteHoverPlayerId = UnassignedSeatId;
      _lastBroadcastRemoteHoverCellIndex = NoHoveredCellIndex;

      _boundLifecycleObserver?.Bind(reconnectController);

      OnSessionStarted?.Invoke(_phase);
      OnLifecycleStateChanged?.Invoke(reconnectController.State);
      BroadcastStateAndDiagnostics(force : true);
      return true;
    }

    public void Tick(float deltaTimeSeconds , bool driveReconnectController = true)
    {
      if(!IsMatchActive) { return; }

      float clampedDelta = deltaTimeSeconds < ZeroSeconds ? ZeroSeconds : deltaTimeSeconds;

      if(_phase == LiveSessionPhase.SinglePlayer)
      {
        if(_session.CurrentState.MatchPhase != MatchPhase.Completed && _session.IsActivePlayerAi) { _session.TickAi(clampedDelta); }

        BroadcastStateAndDiagnostics(force : false);
        return;
      }

      if(driveReconnectController && _reconnectController != null) { _reconnectController.Tick(clampedDelta); }

      SessionLifecycleState currentLifecycleState = LifecycleState;
      if(currentLifecycleState != _lastBroadcastLifecycleState)
      {
        _lastBroadcastLifecycleState = currentLifecycleState;
        if(currentLifecycleState != SessionLifecycleState.Active) { _session.ClearRemoteHoverPreview(); }

        OnLifecycleStateChanged?.Invoke(currentLifecycleState);
      }

      if(_reconnectController == null || _reconnectController.IsReadyForGameplay)
      {
        if(_reconnectController == null) { _session.Poll(); }

        if(IsLocalHost && _session.CurrentState.MatchPhase != MatchPhase.Completed && _session.IsActivePlayerAi) { _session.TickAi(clampedDelta); }
      }

      BroadcastStateAndDiagnostics(force : false);
      BroadcastRemoteHoverIfChanged(force : false);
    }

    public bool TrySubmitLocalMove(byte cellIndex)
    {
      if(!CanLocalPlayerAct) { return false; }

      if(!_session.TrySubmitLocalMove(cellIndex , out _)) { return false; }

      BroadcastStateAndDiagnostics(force : false);
      BroadcastRemoteHoverIfChanged(force : false);
      return true;
    }

    public bool TrySubmitLocalHoverPreview(byte cellIndex)
    {
      if(!IsOnlineSession || !CanLocalPlayerAct) { return false; }

      return _session.TrySendHoverPreview(cellIndex);
    }

    public bool TryClearLocalHoverPreview()
    {
      if(!IsOnlineSession || !CanLocalPlayerAct) { return false; }

      return _session.TryClearHoverPreview();
    }

    public bool TryRematchSinglePlayer(uint newMatchSeed)
    {
      if(_phase != LiveSessionPhase.SinglePlayer) { return false; }

      StartSinglePlayerMatch(_activeConfig , newMatchSeed);
      return true;
    }

    public void EndSession(bool disposeTransport = true) => EndSessionInternal(disposeTransport , notifyEnded : true);

    public void Dispose()
    {
      UnbindLobbyController();
      EndSessionInternal(disposeTransport : true , notifyEnded : false);
    }

    private void HandleSinglePlayerStartRequested(MatchSetupConfig config , uint matchSeed) => StartSinglePlayerMatch(config , matchSeed);

    private void HandleOnlineMatchReadyForHandoff(MatchHandshakePacket handshake , MatchSetupConfig config , RoomLobbyClient lobbyClient)
    {
      if(_boundLobbyController == null) { return; }

      TryCompleteOnlineHandoff(lobbyClient , handshake , config , _boundLobbyController.RelayBaseUrl , _boundLobbyController.ActiveRoomCode.AsSpan() , _boundLifecycleObserver);
    }

    private void EndSessionInternal(bool disposeTransport , bool notifyEnded)
    {
      bool wasActive = _phase != LiveSessionPhase.Lobby;

      if(IsOnlineSession && CanLocalPlayerAct) { _session.TryClearHoverPreview(); }

      _boundLifecycleObserver?.Unbind();
      _reconnectController?.Deactivate();
      _reconnectController = null;

      if(disposeTransport) { _transport?.Dispose(); }

      _transport = null;
      _session = null;
      _activeHandshake = default;
      _localPlayerId = UnassignedSeatId;
      _hostPlayerId = UnassignedSeatId;
      _activeRoomCode = string.Empty;
      _relayBaseUrl = string.Empty;
      _phase = LiveSessionPhase.Lobby;
      _hasBroadcastInitialState = false;

      bool hadRemoteHover = _lastBroadcastRemoteHoverCellIndex != NoHoveredCellIndex || _lastBroadcastRemoteHoverPlayerId != UnassignedSeatId;
      _lastBroadcastRemoteHoverPlayerId = UnassignedSeatId;
      _lastBroadcastRemoteHoverCellIndex = NoHoveredCellIndex;
      if(hadRemoteHover && notifyEnded) { OnRemoteHoverChanged?.Invoke(UnassignedSeatId , NoHoveredCellIndex); }

      if(_lastBroadcastLifecycleState != SessionLifecycleState.Inactive)
      {
        _lastBroadcastLifecycleState = SessionLifecycleState.Inactive;
        if(notifyEnded) { OnLifecycleStateChanged?.Invoke(SessionLifecycleState.Inactive); }
      }

      if(wasActive && notifyEnded) { OnSessionEnded?.Invoke(); }
    }

    private void BroadcastStateAndDiagnostics(bool force)
    {
      if(_session == null) { return; }

      ProximityGameState state = _session.CurrentState;
      ulong stateHash = _session.CurrentStateHash;
      uint rollbackCount = _session.Reconciler.RollbackCount;

      bool stateChanged = force || !_hasBroadcastInitialState || stateHash != _lastBroadcastStateHash || state.SimulationTick != _lastBroadcastTick;
      bool diagnosticsChanged = stateChanged || rollbackCount != _lastBroadcastRollbackCount;

      if(stateChanged)
      {
        _lastBroadcastStateHash = stateHash;
        _lastBroadcastTick = state.SimulationTick;
        _hasBroadcastInitialState = true;
        OnStateChanged?.Invoke(state);
      }

      if(diagnosticsChanged)
      {
        _lastBroadcastRollbackCount = rollbackCount;
        BroadcastDiagnostics();
      }
    }

    private void BroadcastDiagnostics()
    {
      if(_session == null) { return; }

      NetworkDiagnosticsSnapshot snapshot = new() { SimulationTick = _session.CurrentState.SimulationTick , SimulatedRttMs = _simulatedRttMs , RollbackCount = _session.Reconciler.RollbackCount };

      OnDiagnosticsChanged?.Invoke(snapshot);
    }

    private void BroadcastRemoteHoverIfChanged(bool force)
    {
      if(_session == null) { return; }

      byte currentPlayerId = _session.HasRemoteHoverPreview ? _session.RemoteHoveredPlayerId : UnassignedSeatId;
      int currentCellIndex = _session.HasRemoteHoverPreview ? _session.RemoteHoveredCellIndex : NoHoveredCellIndex;

      if(!force && currentPlayerId == _lastBroadcastRemoteHoverPlayerId && currentCellIndex == _lastBroadcastRemoteHoverCellIndex) { return; }

      _lastBroadcastRemoteHoverPlayerId = currentPlayerId;
      _lastBroadcastRemoteHoverCellIndex = currentCellIndex;
      OnRemoteHoverChanged?.Invoke(currentPlayerId , currentCellIndex);
    }
  }
}