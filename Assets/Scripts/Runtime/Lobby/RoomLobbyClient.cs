namespace Runtime.Lobby
{
  using State;
  using System;
  using Transport;

  public sealed class RoomLobbyClient
  {
    private const int MaxFramesPerPoll = 32;
    private const int StartIndex = 0;
    private const byte UnassignedPeerId = 0;
    private const uint VersionIncrement = 1u;
    private const int ZeroAttempt = 0;
    private const int ZeroOffset = 0;
    private const byte ZeroTileBudget = 0;
    private const uint ZeroVersion = 0u;

    private readonly byte[] _receiveBuffer;
    private readonly string[] _seatDisplayNames;
    private readonly byte[] _sendBuffer;
    private readonly IWebSocketClient _socketClient;

    private bool _displayNameSent;
    private bool _handedOffToTransport;
    private bool _hasReceivedMatchHandshake;
    private bool _joinRequestSent;
    private LobbyErrorCode _lastError;
    private string _pendingDisplayName = string.Empty;
    private byte _pendingRequestedPlayerCount;
    private LobbyRoomPhase _phase;
    private uint _profileVersion;
    private MatchHandshakePacket _receivedMatchHandshake;
    private RoomSeatRoster _roster;

    public LobbyRoomPhase Phase => _phase;
    public RoomSeatRoster Roster => _roster;
    public LobbyErrorCode LastError => _lastError;
    public bool HasJoinedRoom => _roster.IsAssigned;
    public bool IsHost => _roster.IsHost;
    public byte LocalSeatId => _roster.AssignedPeerId;
    public bool HasReceivedMatchHandshake => _hasReceivedMatchHandshake;
    public MatchHandshakePacket ReceivedMatchHandshake => _receivedMatchHandshake;
    public bool IsSocketConnected => _socketClient.IsConnected;
    public IWebSocketClient SocketClient => _socketClient;
    public uint ProfileVersion => _profileVersion;

    public RoomLobbyClient(IWebSocketClient socketClient)
    {
      _socketClient = socketClient ?? throw new ArgumentNullException(nameof(socketClient));
      _sendBuffer = new byte[LobbyPacketCodec.MaxControlFrameSize];
      _receiveBuffer = new byte[Math.Max(_socketClient.MaxMessageSize , LobbyPacketCodec.MaxControlFrameSize)];
      _seatDisplayNames = new string[ProximityGameState.MaxPlayerCount];
      ClearSeatDisplayNames();
      _phase = LobbyRoomPhase.Disconnected;
    }

    public bool TryConnectAndJoin(string relayBaseUrl , ReadOnlySpan<char> roomCode , byte requestedPlayerCount) => TryConnectAndJoin(relayBaseUrl , roomCode , requestedPlayerCount , displayName : null);

    public bool TryConnectAndJoin(string relayBaseUrl , ReadOnlySpan<char> roomCode , byte requestedPlayerCount , string displayName)
    {
      if(_handedOffToTransport) { return false; }

      if(requestedPlayerCount < ProximityGameState.MinPlayerCount || requestedPlayerCount > ProximityGameState.MaxPlayerCount) { return false; }

      if(!RoomInviteUriUtility.TryBuildRelayWebSocketUri(relayBaseUrl , roomCode , out string webSocketUri))
      {
        _lastError = LobbyErrorCode.InvalidRoomCode;
        return false;
      }

      ResetSessionState();
      _pendingRequestedPlayerCount = requestedPlayerCount;
      _pendingDisplayName = PlayerDisplayNameUtility.Sanitise(displayName);

      if(!_socketClient.TryConnect(webSocketUri))
      {
        _phase = LobbyRoomPhase.Disconnected;
        return false;
      }

      _phase = LobbyRoomPhase.Connecting;
      return true;
    }

    public void Poll()
    {
      if(_handedOffToTransport || _phase == LobbyRoomPhase.Disconnected || _phase == LobbyRoomPhase.Closed) { return; }

      _socketClient.Poll();

      WebSocketConnectionState socketState = _socketClient.State;
      if(socketState == WebSocketConnectionState.Disconnected || socketState == WebSocketConnectionState.Faulted)
      {
        _phase = LobbyRoomPhase.Disconnected;
        return;
      }

      if(socketState != WebSocketConnectionState.Connected) { return; }

      if(!_joinRequestSent)
      {
        if(LobbyPacketCodec.TryEncodeJoinRoom(_pendingRequestedPlayerCount , PacketHeader.CurrentProtocolVersion , _sendBuffer , out int bytesWritten)) { _joinRequestSent = _socketClient.TrySendBinary(new ReadOnlySpan<byte>(_sendBuffer , ZeroOffset , bytesWritten)); }
      }

      if(_joinRequestSent && !_displayNameSent && !string.IsNullOrEmpty(_pendingDisplayName))
      {
        if(LobbyPacketCodec.TryEncodeSetDisplayName(_pendingDisplayName , _sendBuffer , out int nameBytesWritten)) { _displayNameSent = _socketClient.TrySendBinary(new ReadOnlySpan<byte>(_sendBuffer , ZeroOffset , nameBytesWritten)); }
      }

      for(int attempt = ZeroAttempt ; attempt < MaxFramesPerPoll ; attempt++)
      {
        if(!_socketClient.TryReceiveBinary(_receiveBuffer , out int bytesReceived)) { break; }

        ReadOnlySpan<byte> frame = new(_receiveBuffer , ZeroOffset , bytesReceived);
        if(!LobbyPacketCodec.TryPeekMessageType(frame , out LobbyMessageType messageType)) { continue; }

        HandleControlFrame(messageType , frame);

        if(_hasReceivedMatchHandshake) { break; }
      }
    }

    public bool TrySetDisplayName(string displayName)
    {
      string sanitised = PlayerDisplayNameUtility.Sanitise(displayName);
      _pendingDisplayName = sanitised;

      if(_handedOffToTransport || !_socketClient.IsConnected) { return false; }

      if(!_joinRequestSent) { return true; }

      if(!LobbyPacketCodec.TryEncodeSetDisplayName(sanitised , _sendBuffer , out int bytesWritten)) { return false; }

      bool sent = _socketClient.TrySendBinary(new ReadOnlySpan<byte>(_sendBuffer , ZeroOffset , bytesWritten));
      if(sent)
      {
        _displayNameSent = true;
        if(HasJoinedRoom)
        {
          int localIndex = _roster.AssignedPeerId - ProximityGameState.Player1Id;
          if(localIndex >= StartIndex && localIndex < _seatDisplayNames.Length)
          {
            _seatDisplayNames[localIndex] = sanitised;
            _profileVersion += VersionIncrement;
          }
        }
      }

      return sent;
    }

    public string GetSeatDisplayName(byte seatId)
    {
      int index = seatId - ProximityGameState.Player1Id;
      if(index < StartIndex || index >= _seatDisplayNames.Length) { return string.Empty; }

      return _seatDisplayNames[index];
    }

    public void CopySeatDisplayNames(string[] destination)
    {
      if(destination == null) { return; }

      int count = Math.Min(destination.Length , _seatDisplayNames.Length);
      for(int i = StartIndex ; i < count ; i++) { destination[i] = _seatDisplayNames[i]; }
    }

    public bool TrySetReady(bool isReady)
    {
      if(_handedOffToTransport || !HasJoinedRoom || _phase != LobbyRoomPhase.WaitingForPlayers || !_socketClient.IsConnected) { return false; }

      if(!LobbyPacketCodec.TryEncodeSetReady(isReady , _sendBuffer , out int bytesWritten)) { return false; }

      return _socketClient.TrySendBinary(new ReadOnlySpan<byte>(_sendBuffer , ZeroOffset , bytesWritten));
    }

    public bool TryDispatchMatchHandshake(uint matchSeed , byte tileBudget , bool requireAllReady , out MatchHandshakePacket requestedPacket , MatchRulesConfig rules = default , bool fillEmptySeatsWithAi = false)
    {
      requestedPacket = default;

      if(_handedOffToTransport || !HasJoinedRoom || _phase != LobbyRoomPhase.WaitingForPlayers || !_socketClient.IsConnected) { return false; }

      if(!IsHost)
      {
        _lastError = LobbyErrorCode.NotHost;
        return false;
      }

      byte occupiedCount = _roster.OccupiedPlayerCount;
      byte targetPlayerCount;
      byte aiSeatMask;

      if(fillEmptySeatsWithAi)
      {
        targetPlayerCount = ProximityGameState.ClampPlayerCount(_roster.MaxPlayerCount);
        aiSeatMask = SeatMaskUtility.ComputeAutoFillAiMask(targetPlayerCount , _roster.OccupiedSeatMask);
      }
      else
      {
        if(occupiedCount < ProximityGameState.MinPlayerCount)
        {
          _lastError = LobbyErrorCode.InsufficientPlayers;
          return false;
        }

        targetPlayerCount = occupiedCount;
        aiSeatMask = SeatMaskUtility.EmptyMask;
      }

      if(requireAllReady && !_roster.AreAllOccupiedSeatsReady)
      {
        _lastError = LobbyErrorCode.PlayersNotReady;
        return false;
      }

      if(tileBudget == ZeroTileBudget) { return false; }

      MatchRulesConfig sanitisedRules = rules.Sanitised();
      MatchHandshakePacket packet = new()
      {
        MatchSeed = matchSeed ,
        PlayerCount = targetPlayerCount ,
        AssignedPlayerId = UnassignedPeerId ,
        TileBudget = tileBudget ,
        HostPlayerId = _roster.HostPeerId ,
        RuleFlags = sanitisedRules.RuleFlags ,
        MinHoleCount = sanitisedRules.MinHoleCount ,
        MaxHoleCount = sanitisedRules.MaxHoleCount ,
        AiSeatMask = aiSeatMask
      };

      if(!LobbyPacketCodec.TryEncodeMatchHandshake(in packet , _sendBuffer , out int bytesWritten)) { return false; }

      if(!_socketClient.TrySendBinary(new ReadOnlySpan<byte>(_sendBuffer , ZeroOffset , bytesWritten))) { return false; }

      _phase = LobbyRoomPhase.Starting;
      requestedPacket = packet;
      return true;
    }

    public bool TryCreateMatchTransport(out WebSocketNetworkTransport transport)
    {
      transport = null;

      if(_handedOffToTransport || !_hasReceivedMatchHandshake || !HasJoinedRoom || !_socketClient.IsConnected) { return false; }

      transport = new(_socketClient , _roster.AssignedPeerId);
      _handedOffToTransport = true;
      return true;
    }

    public void LeaveRoom()
    {
      if(!_handedOffToTransport) { _socketClient.Close(); }

      ResetSessionState();
      _handedOffToTransport = false;
      _phase = LobbyRoomPhase.Disconnected;
    }

    private void ResetSessionState()
    {
      _joinRequestSent = false;
      _displayNameSent = false;
      _hasReceivedMatchHandshake = false;
      _lastError = LobbyErrorCode.None;
      _pendingDisplayName = string.Empty;
      _pendingRequestedPlayerCount = UnassignedPeerId;
      _profileVersion = ZeroVersion;
      _receivedMatchHandshake = default;
      _roster = default;
      ClearSeatDisplayNames();
    }

    private void ClearSeatDisplayNames()
    {
      for(int i = StartIndex ; i < _seatDisplayNames.Length ; i++) { _seatDisplayNames[i] = string.Empty; }
    }

    private void HandleControlFrame(LobbyMessageType messageType , ReadOnlySpan<byte> frame)
    {
      switch(messageType)
      {
        case LobbyMessageType.SeatRoster :

          if(LobbyPacketCodec.TryDecodeSeatRoster(frame , out RoomSeatRoster roster))
          {
            _roster = roster;
            _lastError = LobbyErrorCode.None;
            _phase = roster.Phase;
          }

        break;

        case LobbyMessageType.SeatProfiles :

          if(LobbyPacketCodec.TryDecodeSeatProfiles(frame , _seatDisplayNames)) { _profileVersion += VersionIncrement; }

        break;

        case LobbyMessageType.MatchHandshake :

          if(LobbyPacketCodec.TryDecodeMatchHandshake(frame , out MatchHandshakePacket handshake) && handshake.AssignedPlayerId == _roster.AssignedPeerId)
          {
            _receivedMatchHandshake = handshake;
            _hasReceivedMatchHandshake = true;
            _lastError = LobbyErrorCode.None;
            _phase = LobbyRoomPhase.InMatch;
          }

        break;

        case LobbyMessageType.RoomError :

          if(LobbyPacketCodec.TryDecodeRoomError(frame , out LobbyErrorCode errorCode))
          {
            _lastError = errorCode;
            if(_phase == LobbyRoomPhase.Starting) { _phase = LobbyRoomPhase.WaitingForPlayers; }
          }

        break;
      }
    }
  }
}