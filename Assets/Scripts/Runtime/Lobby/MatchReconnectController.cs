namespace Runtime.Lobby
{
  using State;
  using System;
  using Transport;

  public sealed class MatchReconnectController
  {
    private const uint CounterIncrement = 1u;
    private const int MaxControlFramesPerTick = 16;
    private const int AttemptIncrement = 1;
    private const int ZeroAttempt = 0;
    private const int ZeroOffset = 0;
    private const float ZeroSeconds = 0.0f;

    private readonly byte[] _controlReceiveBuffer;
    private readonly byte[] _controlSendBuffer;
    private readonly byte _localSeatId;
    private readonly ReconnectPolicy _policy;
    private readonly byte[] _resyncPacketBuffer;
    private readonly string _roomWebSocketUri;
    private readonly ProximityPeerSession _session;
    private readonly IWebSocketClient _socketClient;
    private readonly WebSocketNetworkTransport _transport;

    private uint _baselineSnapshotsApplied;
    private byte _hostSeatId;
    private bool _isPaused;
    private SessionLifecycleMetrics _metrics;
    private int _reconnectAttempts;
    private bool _rejoinSent;
    private int _resyncRequestAttempts;
    private float _resyncTimerSeconds;
    private float _retryTimerSeconds;
    private float _stateTimerSeconds;

    public SessionLifecycleState State => _metrics.State;
    public SessionLifecycleMetrics Metrics => _metrics;
    public byte LocalSeatId => _localSeatId;
    public byte HostSeatId => _hostSeatId;
    public bool IsPaused => _isPaused;
    public bool IsReadyForGameplay => _metrics.State == SessionLifecycleState.Active && !_isPaused;

    public MatchReconnectController(IWebSocketClient socketClient , WebSocketNetworkTransport transport , ProximityPeerSession session , string relayBaseUrl , ReadOnlySpan<char> roomCode , byte localSeatId , byte hostSeatId , ReconnectPolicy? policy = null)
    {
      _socketClient = socketClient ?? throw new ArgumentNullException(nameof(socketClient));
      _transport = transport ?? throw new ArgumentNullException(nameof(transport));
      _session = session ?? throw new ArgumentNullException(nameof(session));

      if(localSeatId < ProximityGameState.Player1Id || localSeatId > ProximityGameState.MaxPlayerCount) { throw new ArgumentOutOfRangeException(nameof(localSeatId)); }

      if(hostSeatId < ProximityGameState.Player1Id || hostSeatId > ProximityGameState.MaxPlayerCount) { throw new ArgumentOutOfRangeException(nameof(hostSeatId)); }

      if(!RoomInviteUriUtility.TryBuildRelayWebSocketUri(relayBaseUrl , roomCode , out _roomWebSocketUri)) { throw new ArgumentException("Invalid relay URL or room code." , nameof(roomCode)); }

      _localSeatId = localSeatId;
      _hostSeatId = hostSeatId;
      _policy = (policy ?? ReconnectPolicy.Default).Sanitised();
      _controlSendBuffer = new byte[LobbyPacketCodec.MaxControlFrameSize];
      _controlReceiveBuffer = new byte[Math.Max(_socketClient.MaxMessageSize , LobbyPacketCodec.MaxControlFrameSize)];
      _resyncPacketBuffer = new byte[ProximityPacketCodec.StateHashDigestPacketSize];
      _metrics.State = SessionLifecycleState.Inactive;
    }

    public void Activate()
    {
      _isPaused = false;
      _reconnectAttempts = ZeroAttempt;
      _resyncRequestAttempts = ZeroAttempt;
      _rejoinSent = false;
      _retryTimerSeconds = ZeroSeconds;
      _resyncTimerSeconds = ZeroSeconds;
      _stateTimerSeconds = ZeroSeconds;
      _metrics.LastError = LobbyErrorCode.None;
      _metrics.State = SessionLifecycleState.Active;
    }

    public void Deactivate()
    {
      _isPaused = false;
      _reconnectAttempts = ZeroAttempt;
      _resyncRequestAttempts = ZeroAttempt;
      _rejoinSent = false;
      _retryTimerSeconds = ZeroSeconds;
      _resyncTimerSeconds = ZeroSeconds;
      _stateTimerSeconds = ZeroSeconds;
      _metrics.State = SessionLifecycleState.Inactive;
    }

    public void NotifyApplicationPaused(bool isPaused)
    {
      if(_metrics.State == SessionLifecycleState.Inactive || _metrics.State == SessionLifecycleState.Failed) { return; }

      if(isPaused)
      {
        if(_isPaused) { return; }

        _isPaused = true;
        _metrics.PauseCount += CounterIncrement;
        _metrics.State = SessionLifecycleState.Paused;
        return;
      }

      if(!_isPaused) { return; }

      _isPaused = false;
      _metrics.ResumeCount += CounterIncrement;

      if(_socketClient.IsConnected)
      {
        BeginResync();
        return;
      }

      _metrics.DisconnectCount += CounterIncrement;
      BeginReconnect(immediateAttempt : true);
    }

    public void NotifyBrowserVisibilityChanged(bool isHidden) => NotifyApplicationPaused(isHidden);

    public void Tick(float deltaTimeSeconds)
    {
      if(_metrics.State == SessionLifecycleState.Inactive || _metrics.State == SessionLifecycleState.Failed || _metrics.State == SessionLifecycleState.Paused) { return; }

      float clampedDelta = deltaTimeSeconds < ZeroSeconds ? ZeroSeconds : deltaTimeSeconds;

      _socketClient.Poll();

      switch(_metrics.State)
      {
        case SessionLifecycleState.Active : TickActive(); break;

        case SessionLifecycleState.Reconnecting : TickReconnecting(clampedDelta); break;

        case SessionLifecycleState.ReclaimingSeat : TickReclaimingSeat(clampedDelta); break;

        case SessionLifecycleState.AwaitingResync : TickAwaitingResync(clampedDelta); break;
      }
    }

    private void TickActive()
    {
      if(!_socketClient.IsConnected)
      {
        _metrics.DisconnectCount += CounterIncrement;
        BeginReconnect(immediateAttempt : true);
        return;
      }

      _session.Poll();
    }

    private void TickReconnecting(float deltaTimeSeconds)
    {
      WebSocketConnectionState socketState = _socketClient.State;

      if(socketState == WebSocketConnectionState.Connected)
      {
        EnterSeatReclaim();
        TickReclaimingSeat(ZeroSeconds);
        return;
      }

      if(socketState == WebSocketConnectionState.Connecting)
      {
        _stateTimerSeconds += deltaTimeSeconds;
        if(_stateTimerSeconds >= _policy.SeatReclaimTimeoutSeconds)
        {
          _socketClient.Close();
          _stateTimerSeconds = ZeroSeconds;
        }

        return;
      }

      if(_retryTimerSeconds > ZeroSeconds)
      {
        _retryTimerSeconds -= deltaTimeSeconds;
        if(_retryTimerSeconds > ZeroSeconds) { return; }
      }

      if(_reconnectAttempts >= _policy.MaxReconnectAttempts)
      {
        _metrics.State = SessionLifecycleState.Failed;
        return;
      }

      _retryTimerSeconds = _policy.ComputeBackoffDelay(_reconnectAttempts);
      _reconnectAttempts += AttemptIncrement;
      _metrics.ReconnectAttemptCount += CounterIncrement;
      _stateTimerSeconds = ZeroSeconds;

      if(_socketClient.TryConnect(_roomWebSocketUri) && _socketClient.State == WebSocketConnectionState.Connected)
      {
        EnterSeatReclaim();
        TickReclaimingSeat(ZeroSeconds);
      }
    }

    private void TickReclaimingSeat(float deltaTimeSeconds)
    {
      if(!_socketClient.IsConnected)
      {
        _metrics.State = SessionLifecycleState.Reconnecting;
        return;
      }

      if(!_rejoinSent)
      {
        if(LobbyPacketCodec.TryEncodeRejoinSeat(_localSeatId , PacketHeader.CurrentProtocolVersion , _controlSendBuffer , out int bytesWritten)) { _rejoinSent = _socketClient.TrySendBinary(new ReadOnlySpan<byte>(_controlSendBuffer , ZeroOffset , bytesWritten)); }
      }

      for(int attempt = ZeroAttempt ; attempt < MaxControlFramesPerTick ; attempt++)
      {
        if(!_socketClient.TryReceiveBinary(_controlReceiveBuffer , out int bytesReceived)) { break; }

        ReadOnlySpan<byte> frame = new(_controlReceiveBuffer , ZeroOffset , bytesReceived);
        if(!LobbyPacketCodec.TryPeekMessageType(frame , out LobbyMessageType messageType)) { continue; }

        if(messageType == LobbyMessageType.RejoinAck)
        {
          if(LobbyPacketCodec.TryDecodeRejoinAck(frame , out RoomRejoinAck ack) && ack.AssignedPeerId == _localSeatId && ack.Phase == LobbyRoomPhase.InMatch)
          {
            _hostSeatId = ack.HostPeerId;
            _reconnectAttempts = ZeroAttempt;
            _metrics.ReconnectSuccessCount += CounterIncrement;
            _metrics.LastError = LobbyErrorCode.None;
            BeginResync();
            return;
          }

          continue;
        }

        if(messageType == LobbyMessageType.RoomError && LobbyPacketCodec.TryDecodeRoomError(frame , out LobbyErrorCode errorCode))
        {
          _metrics.LastError = errorCode;
          _socketClient.Close();

          if(errorCode == LobbyErrorCode.ProtocolMismatch)
          {
            _metrics.State = SessionLifecycleState.Failed;
            return;
          }

          _metrics.State = SessionLifecycleState.Reconnecting;
          return;
        }
      }

      _stateTimerSeconds += deltaTimeSeconds;
      if(_stateTimerSeconds >= _policy.SeatReclaimTimeoutSeconds)
      {
        _socketClient.Close();
        _metrics.State = SessionLifecycleState.Reconnecting;
      }
    }

    private void TickAwaitingResync(float deltaTimeSeconds)
    {
      if(!_socketClient.IsConnected)
      {
        _metrics.DisconnectCount += CounterIncrement;
        BeginReconnect(immediateAttempt : true);
        return;
      }

      if(_resyncTimerSeconds > ZeroSeconds) { _resyncTimerSeconds -= deltaTimeSeconds; }

      if(_resyncTimerSeconds <= ZeroSeconds)
      {
        if(_resyncRequestAttempts >= _policy.MaxResyncRequests)
        {
          _metrics.State = SessionLifecycleState.Failed;
          return;
        }

        SendAuthoritativeResyncProbe();
      }

      _session.Poll();

      if(_session.Metrics.SnapshotsApplied > _baselineSnapshotsApplied)
      {
        _metrics.ResyncCompletedCount += CounterIncrement;
        _metrics.State = SessionLifecycleState.Active;
      }
    }

    private void BeginReconnect(bool immediateAttempt)
    {
      _reconnectAttempts = ZeroAttempt;
      _rejoinSent = false;
      _stateTimerSeconds = ZeroSeconds;
      _retryTimerSeconds = immediateAttempt ? ZeroSeconds : _policy.ComputeBackoffDelay(ZeroAttempt);
      _metrics.State = SessionLifecycleState.Reconnecting;
    }

    private void EnterSeatReclaim()
    {
      _rejoinSent = false;
      _stateTimerSeconds = ZeroSeconds;
      _metrics.State = SessionLifecycleState.ReclaimingSeat;
    }

    private void BeginResync()
    {
      _resyncRequestAttempts = ZeroAttempt;
      _resyncTimerSeconds = ZeroSeconds;

      if(_localSeatId == _hostSeatId)
      {
        _metrics.ResyncRequestCount += CounterIncrement;
        _session.TryBroadcastStateHashDigest(TransportDeliveryMode.Reliable);
        _metrics.ResyncCompletedCount += CounterIncrement;
        _metrics.State = SessionLifecycleState.Active;
        return;
      }

      _baselineSnapshotsApplied = _session.Metrics.SnapshotsApplied;
      _metrics.State = SessionLifecycleState.AwaitingResync;
      SendAuthoritativeResyncProbe();
    }

    private void SendAuthoritativeResyncProbe()
    {
      StateHashDigestPacket probe = new() { SimulationTick = _session.CurrentState.SimulationTick , StateHash = ~_session.CurrentStateHash , SenderPlayerId = _localSeatId };

      if(ProximityPacketCodec.TryEncodeStateHashDigest(in probe , _resyncPacketBuffer , out int bytesWritten)) { _transport.TrySend(_hostSeatId , new ReadOnlySpan<byte>(_resyncPacketBuffer , ZeroOffset , bytesWritten) , TransportDeliveryMode.Reliable); }

      _resyncRequestAttempts += AttemptIncrement;
      _metrics.ResyncRequestCount += CounterIncrement;
      _resyncTimerSeconds = _policy.ResyncRetryIntervalSeconds;
    }
  }
}