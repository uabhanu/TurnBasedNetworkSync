namespace Runtime.Presentation
{
  using Lobby;
  using State;
  using System;
  using Transport;

  public sealed class LobbySetupController
  {
    private const int StartIndex = 0;
    private const byte ZeroMask = 0;

    private const string StatusCreateRoomFailed = "Could not create online room.";
    private const string StatusCreatingRoom = "Connecting to room...";
    private const string StatusDefaultOnline = "Create a room or enter a 6-character code / invite link.";
    private const string StatusDefaultSinglePlayer = "Configure players and rules, then start Single Player.";
    private const string StatusInviteApplied = "Invite link loaded. Ready to join room.";
    private const string StatusInvalidCode = "Enter a valid 6-character room code or ?room= invite link.";
    private const string StatusJoinFailed = "Failed to connect to relay server.";
    private const string StatusMatchStarting = "Starting match...";
    private const string StatusNoLobbyClient = "Online relay client is not bound.";
    private const string StatusReadyToStart = "All players ready. Host can start match.";
    private const string StatusWaitingForHost = "Waiting for host to start the match...";
    private const string StatusWaitingForPlayers = "Waiting for players to join or enable AI seat-fill.";
    private const string StatusWaitingForReady = "Waiting for all seated players to mark Ready.";

    private string _activeRoomCode = string.Empty;
    private MatchSetupConfig _config;
    private bool _handoffDispatched;
    private string _inviteBaseUrl;
    private string _inviteUrl = string.Empty;
    private LobbyErrorCode _lastError;
    private RoomLobbyClient _lobbyClient;
    private string _localDisplayName = string.Empty;
    private bool _localReady;
    private string _pendingJoinCode = string.Empty;
    private string _relayBaseUrl;
    private string _statusMessage;

    public const string DefaultInviteBaseUrl = "https://proximity.pages.dev";
    public const string DefaultRelayBaseUrl = "wss://proximity-room-relay.workers.dev";

    public event Action<MatchHandshakePacket , MatchSetupConfig , RoomLobbyClient> OnOnlineMatchReadyForHandoff;
    public event Action<MatchSetupConfig , uint> OnSinglePlayerStartRequested;
    public event Action OnStateChanged;

    public MatchSetupConfig Config => _config;
    public RoomLobbyClient LobbyClient => _lobbyClient;
    public string RelayBaseUrl => _relayBaseUrl;
    public string InviteBaseUrl => _inviteBaseUrl;
    public string ActiveRoomCode => _activeRoomCode;
    public string PendingJoinCode => _pendingJoinCode;
    public string InviteUrl => _inviteUrl;
    public string LocalDisplayName => _localDisplayName;
    public string StatusMessage => _statusMessage;
    public LobbyErrorCode LastError => _lastError;
    public bool LocalReady => _localReady;
    public bool HasJoinedOnlineRoom => _lobbyClient != null && _lobbyClient.HasJoinedRoom;
    public bool IsOnlineHost => _lobbyClient != null && _lobbyClient.IsHost;
    public byte LocalSeatId => _lobbyClient != null ? _lobbyClient.LocalSeatId : ProximityGameState.Player1Id;
    public LobbyRoomPhase RoomPhase => _lobbyClient != null ? _lobbyClient.Phase : LobbyRoomPhase.Disconnected;
    public RoomSeatRoster Roster => _lobbyClient != null ? _lobbyClient.Roster : default;
    public bool IsInOnlineRoomFlow => _config.Mode == MatchPlayMode.OnlineMultiplayer && _lobbyClient != null && _lobbyClient.Phase != LobbyRoomPhase.Disconnected && _lobbyClient.Phase != LobbyRoomPhase.Closed;

    public bool CanHostStartMatch
    {
      get
      {
        if(_config.Mode != MatchPlayMode.OnlineMultiplayer || _lobbyClient == null || !_lobbyClient.HasJoinedRoom || !_lobbyClient.IsHost) { return false; }

        if(_lobbyClient.Phase != LobbyRoomPhase.WaitingForPlayers) { return false; }

        RoomSeatRoster roster = _lobbyClient.Roster;
        if(!roster.AreAllOccupiedSeatsReady) { return false; }

        return _config.FillEmptySeatsWithAi || roster.OccupiedPlayerCount >= ProximityGameState.MinPlayerCount;
      }
    }

    public byte EffectivePlayerCount
    {
      get
      {
        if(HasJoinedOnlineRoom && Roster.MaxPlayerCount >= ProximityGameState.MinPlayerCount) { return Roster.MaxPlayerCount; }

        return _config.PlayerCount;
      }
    }

    public byte PreviewAiSeatMask
    {
      get
      {
        if(_config.Mode == MatchPlayMode.SinglePlayer) { return SeatMaskUtility.BuildSinglePlayerAiMask(_config.PlayerCount , ProximityGameState.Player1Id); }

        if(!_config.FillEmptySeatsWithAi) { return ZeroMask; }

        byte occupiedMask = HasJoinedOnlineRoom ? Roster.OccupiedSeatMask : SeatMaskUtility.CreateSeatBit(ProximityGameState.Player1Id);
        return SeatMaskUtility.ComputeAutoFillAiMask(EffectivePlayerCount , occupiedMask);
      }
    }

    public LobbySetupController(RoomLobbyClient lobbyClient = null , string relayBaseUrl = DefaultRelayBaseUrl , string inviteBaseUrl = DefaultInviteBaseUrl)
    {
      _lobbyClient = lobbyClient;
      _relayBaseUrl = string.IsNullOrWhiteSpace(relayBaseUrl) ? DefaultRelayBaseUrl : relayBaseUrl;
      _inviteBaseUrl = string.IsNullOrWhiteSpace(inviteBaseUrl) ? DefaultInviteBaseUrl : inviteBaseUrl;
      _config = MatchSetupConfig.CreateDefault();
      _statusMessage = StatusDefaultSinglePlayer;
    }

    public void BindLobbyClient(RoomLobbyClient lobbyClient)
    {
      _lobbyClient = lobbyClient;
      _handoffDispatched = false;
      _localReady = false;
      RefreshStatusMessage();
      NotifyChanged();
    }

    public void SetEndpoints(string relayBaseUrl , string inviteBaseUrl)
    {
      if(!string.IsNullOrWhiteSpace(relayBaseUrl)) { _relayBaseUrl = relayBaseUrl; }

      if(!string.IsNullOrWhiteSpace(inviteBaseUrl)) { _inviteBaseUrl = inviteBaseUrl; }

      RebuildInviteUrl();
      NotifyChanged();
    }

    public void SetLocalDisplayName(string rawDisplayName)
    {
      string sanitised = PlayerDisplayNameUtility.Sanitise(rawDisplayName);
      if(string.Equals(_localDisplayName , sanitised , StringComparison.Ordinal)) { return; }

      _localDisplayName = sanitised;

      if(_config.Mode == MatchPlayMode.OnlineMultiplayer && _lobbyClient != null && _lobbyClient.IsSocketConnected && _lobbyClient.Phase != LobbyRoomPhase.InMatch) { _lobbyClient.TrySetDisplayName(_localDisplayName); }

      NotifyChanged();
    }

    public void SetMode(MatchPlayMode mode)
    {
      if(_config.Mode == mode) { return; }

      if(mode == MatchPlayMode.SinglePlayer && HasJoinedOnlineRoom) { LeaveRoom(); }

      _config.Mode = mode;
      if(mode == MatchPlayMode.SinglePlayer) { _config.FillEmptySeatsWithAi = true; }

      _config = _config.Sanitised();
      _lastError = LobbyErrorCode.None;
      RefreshStatusMessage();
      NotifyChanged();
    }

    public void SetPlayerCount(byte playerCount)
    {
      if(HasJoinedOnlineRoom) { return; }

      byte clamped = ProximityGameState.ClampPlayerCount(playerCount);
      if(_config.PlayerCount == clamped) { return; }

      _config.PlayerCount = clamped;
      _config = _config.Sanitised();
      NotifyChanged();
    }

    public void SetFillEmptySeatsWithAi(bool fillEmptySeatsWithAi)
    {
      if(_config.Mode == MatchPlayMode.SinglePlayer) { return; }

      if(HasJoinedOnlineRoom && !IsOnlineHost) { return; }

      if(_config.FillEmptySeatsWithAi == fillEmptySeatsWithAi) { return; }

      _config.FillEmptySeatsWithAi = fillEmptySeatsWithAi;
      RefreshStatusMessage();
      NotifyChanged();
    }

    public void SetRandomTurns(bool randomTurns)
    {
      if(HasJoinedOnlineRoom && !IsOnlineHost) { return; }

      if(_config.RandomTurns == randomTurns) { return; }

      _config.RandomTurns = randomTurns;
      NotifyChanged();
    }

    public void SetEnableHoles(bool enableHoles)
    {
      if(HasJoinedOnlineRoom && !IsOnlineHost) { return; }

      if(_config.EnableHoles == enableHoles) { return; }

      _config.EnableHoles = enableHoles;
      NotifyChanged();
    }

    public void SetHoleBounds(byte minHoleCount , byte maxHoleCount)
    {
      if(HasJoinedOnlineRoom && !IsOnlineHost) { return; }

      byte clampedMin = minHoleCount > MatchSetupConfig.MaxSelectableHoles ? MatchSetupConfig.MaxSelectableHoles : minHoleCount;
      byte clampedMax = maxHoleCount > MatchSetupConfig.MaxSelectableHoles ? MatchSetupConfig.MaxSelectableHoles : maxHoleCount;
      if(clampedMin > clampedMax) { clampedMax = clampedMin; }

      if(_config.MinHoleCount == clampedMin && _config.MaxHoleCount == clampedMax) { return; }

      _config.MinHoleCount = clampedMin;
      _config.MaxHoleCount = clampedMax;
      NotifyChanged();
    }

    public void StepMinHoleCount(int delta)
    {
      int nextMin = Math.Clamp(_config.MinHoleCount + delta , 0 , MatchSetupConfig.MaxSelectableHoles);
      int nextMax = _config.MaxHoleCount < nextMin ? nextMin : _config.MaxHoleCount;
      SetHoleBounds((byte)nextMin , (byte)nextMax);
    }

    public void StepMaxHoleCount(int delta)
    {
      int nextMax = Math.Clamp(_config.MaxHoleCount + delta , 0 , MatchSetupConfig.MaxSelectableHoles);
      int nextMin = _config.MinHoleCount > nextMax ? nextMax : _config.MinHoleCount;
      SetHoleBounds((byte)nextMin , (byte)nextMax);
    }

    public bool TryCreateRoom(uint codeSeed , out string generatedCode)
    {
      generatedCode = string.Empty;

      Span<char> codeBuffer = stackalloc char[RoomCodeUtility.RoomCodeLength];
      if(!RoomCodeUtility.TryGenerateCode(codeSeed , codeBuffer))
      {
        _statusMessage = StatusCreateRoomFailed;
        NotifyChanged();
        return false;
      }

      generatedCode = new string(codeBuffer);
      return TryConnectRoomWithNormalisedCode(generatedCode);
    }

    public bool TryJoinRoom(string rawRoomCodeOrUrl)
    {
      if(!TryExtractNormalisedRoomCode(rawRoomCodeOrUrl , out string normalisedCode))
      {
        _lastError = LobbyErrorCode.InvalidRoomCode;
        _statusMessage = StatusInvalidCode;
        NotifyChanged();
        return false;
      }

      return TryConnectRoomWithNormalisedCode(normalisedCode);
    }

    public bool TryApplyLaunchInviteUrl(string launchUrl , bool autoJoinIfBound = true)
    {
      if(string.IsNullOrWhiteSpace(launchUrl)) { return false; }

      Span<char> extracted = stackalloc char[RoomCodeUtility.RoomCodeLength];
      if(!RoomInviteUriUtility.TryExtractRoomCodeFromUrl(launchUrl.AsSpan() , extracted)) { return false; }

      string roomCode = new(extracted);
      _config.Mode = MatchPlayMode.OnlineMultiplayer;
      _pendingJoinCode = roomCode;
      _activeRoomCode = roomCode;
      RebuildInviteUrl();
      _statusMessage = StatusInviteApplied;
      NotifyChanged();

      if(autoJoinIfBound && _lobbyClient != null) { return TryConnectRoomWithNormalisedCode(roomCode); }

      return true;
    }

    public bool TryToggleReady() => TrySetReady(!_localReady);

    public bool TrySetReady(bool isReady)
    {
      if(_config.Mode != MatchPlayMode.OnlineMultiplayer || _lobbyClient == null || !_lobbyClient.HasJoinedRoom) { return false; }

      if(!_lobbyClient.TrySetReady(isReady)) { return false; }

      _localReady = isReady;
      RefreshStatusMessage();
      NotifyChanged();
      return true;
    }

    public bool TryStartMatch(uint matchSeed)
    {
      _config = _config.Sanitised();

      if(_config.Mode == MatchPlayMode.SinglePlayer)
      {
        _lastError = LobbyErrorCode.None;
        _statusMessage = StatusMatchStarting;
        NotifyChanged();
        OnSinglePlayerStartRequested?.Invoke(_config , matchSeed);
        return true;
      }

      if(_lobbyClient == null)
      {
        _statusMessage = StatusNoLobbyClient;
        NotifyChanged();
        return false;
      }

      if(!CanHostStartMatch)
      {
        RefreshStatusMessage();
        NotifyChanged();
        return false;
      }

      MatchSetupConfig dispatchConfig = _config;
      dispatchConfig.PlayerCount = EffectivePlayerCount;
      MatchRulesConfig rules = dispatchConfig.ToMatchRulesConfig();
      byte tileBudget = dispatchConfig.ComputeFairBoardTileBudget();

      bool dispatched = _lobbyClient.TryDispatchMatchHandshake(matchSeed , tileBudget , requireAllReady : true , out _ , rules , fillEmptySeatsWithAi : dispatchConfig.FillEmptySeatsWithAi);
      if(!dispatched)
      {
        _lastError = _lobbyClient.LastError;
        RefreshStatusMessage();
        NotifyChanged();
        return false;
      }

      _lastError = LobbyErrorCode.None;
      _statusMessage = StatusMatchStarting;
      NotifyChanged();
      return true;
    }

    public void LeaveRoom()
    {
      _lobbyClient?.LeaveRoom();
      _activeRoomCode = string.Empty;
      _inviteUrl = string.Empty;
      _localReady = false;
      _handoffDispatched = false;
      _lastError = LobbyErrorCode.None;
      RefreshStatusMessage();
      NotifyChanged();
    }

    public void Poll()
    {
      if(_lobbyClient == null || _config.Mode != MatchPlayMode.OnlineMultiplayer) { return; }

      LobbyRoomPhase previousPhase = _lobbyClient.Phase;
      RoomSeatRoster previousRoster = _lobbyClient.Roster;
      LobbyErrorCode previousError = _lobbyClient.LastError;
      bool previousHandshake = _lobbyClient.HasReceivedMatchHandshake;
      uint previousProfileVersion = _lobbyClient.ProfileVersion;

      _lobbyClient.Poll();

      bool stateChanged = _lobbyClient.Phase != previousPhase || !_lobbyClient.Roster.Equals(previousRoster) || _lobbyClient.LastError != previousError || _lobbyClient.HasReceivedMatchHandshake != previousHandshake || _lobbyClient.ProfileVersion != previousProfileVersion;

      if(_lobbyClient.HasJoinedRoom)
      {
        _config.PlayerCount = ProximityGameState.ClampPlayerCount(_lobbyClient.Roster.MaxPlayerCount);
        _localReady = _lobbyClient.Roster.IsSeatReady(_lobbyClient.LocalSeatId);
      }

      if(_lobbyClient.LastError != LobbyErrorCode.None) { _lastError = _lobbyClient.LastError; }

      if(stateChanged)
      {
        RefreshStatusMessage();
        NotifyChanged();
      }

      if(_lobbyClient.HasReceivedMatchHandshake && !_handoffDispatched)
      {
        _handoffDispatched = true;
        MatchSetupConfig resolvedConfig = _config;
        resolvedConfig.PlayerCount = _lobbyClient.ReceivedMatchHandshake.PlayerCount;
        OnOnlineMatchReadyForHandoff?.Invoke(_lobbyClient.ReceivedMatchHandshake , resolvedConfig , _lobbyClient);
      }
    }

    public LobbySeatOccupancy GetSeatOccupancy(byte seatId)
    {
      RoomSeatRoster roster = Roster;
      return _config.GetSeatOccupancy(seatId , in roster , HasJoinedOnlineRoom);
    }

    public string GetSeatDisplayName(byte seatId)
    {
      if(seatId < ProximityGameState.Player1Id || seatId > ProximityGameState.MaxPlayerCount) { return string.Empty; }

      if(_config.Mode == MatchPlayMode.SinglePlayer) { return seatId == ProximityGameState.Player1Id ? _localDisplayName : string.Empty; }

      if(HasJoinedOnlineRoom)
      {
        string syncedName = _lobbyClient.GetSeatDisplayName(seatId);
        if(!string.IsNullOrEmpty(syncedName)) { return syncedName; }

        return seatId == _lobbyClient.LocalSeatId ? _localDisplayName : string.Empty;
      }

      return seatId == ProximityGameState.Player1Id ? _localDisplayName : string.Empty;
    }

    public void CopyResolvedSeatDisplayNames(string[] destination)
    {
      if(destination == null) { return; }

      int count = Math.Min(destination.Length , ProximityGameState.MaxPlayerCount);
      for(int i = StartIndex ; i < count ; i++) { destination[i] = GetSeatDisplayName((byte)(i + ProximityGameState.Player1Id)); }
    }

    public static bool TryExtractNormalisedRoomCode(string rawInput , out string normalisedCode)
    {
      normalisedCode = string.Empty;
      if(string.IsNullOrWhiteSpace(rawInput)) { return false; }

      Span<char> codeBuffer = stackalloc char[RoomCodeUtility.RoomCodeLength];
      ReadOnlySpan<char> inputSpan = rawInput.AsSpan();

      if(RoomInviteUriUtility.TryExtractRoomCodeFromUrl(inputSpan , codeBuffer))
      {
        normalisedCode = new string(codeBuffer);
        return true;
      }

      if(RoomCodeUtility.TryNormalise(inputSpan , codeBuffer))
      {
        normalisedCode = new string(codeBuffer);
        return true;
      }

      return false;
    }

    private bool TryConnectRoomWithNormalisedCode(string normalisedCode)
    {
      _config.Mode = MatchPlayMode.OnlineMultiplayer;
      _pendingJoinCode = normalisedCode;
      _activeRoomCode = normalisedCode;
      _localReady = false;
      _handoffDispatched = false;
      _lastError = LobbyErrorCode.None;
      RebuildInviteUrl();

      if(_lobbyClient == null)
      {
        _statusMessage = StatusNoLobbyClient;
        NotifyChanged();
        return false;
      }

      bool started = _lobbyClient.TryConnectAndJoin(_relayBaseUrl , normalisedCode.AsSpan() , _config.PlayerCount , _localDisplayName);
      if(!started)
      {
        _lastError = _lobbyClient.LastError;
        _statusMessage = StatusJoinFailed;
        NotifyChanged();
        return false;
      }

      _statusMessage = StatusCreatingRoom;
      NotifyChanged();
      return true;
    }

    private void RebuildInviteUrl()
    {
      if(string.IsNullOrEmpty(_activeRoomCode))
      {
        _inviteUrl = string.Empty;
        return;
      }

      if(!RoomInviteUriUtility.TryBuildInviteUrl(_inviteBaseUrl , _activeRoomCode.AsSpan() , out _inviteUrl)) { _inviteUrl = string.Empty; }
    }

    private void RefreshStatusMessage()
    {
      if(_config.Mode == MatchPlayMode.SinglePlayer)
      {
        _statusMessage = StatusDefaultSinglePlayer;
        return;
      }

      if(_lastError != LobbyErrorCode.None)
      {
        _statusMessage = FormatErrorMessage(_lastError);
        return;
      }

      if(_lobbyClient == null || _lobbyClient.Phase == LobbyRoomPhase.Disconnected || _lobbyClient.Phase == LobbyRoomPhase.Closed)
      {
        _statusMessage = StatusDefaultOnline;
        return;
      }

      if(_lobbyClient.Phase == LobbyRoomPhase.Connecting)
      {
        _statusMessage = StatusCreatingRoom;
        return;
      }

      if(_lobbyClient.Phase == LobbyRoomPhase.Starting || _lobbyClient.Phase == LobbyRoomPhase.InMatch)
      {
        _statusMessage = StatusMatchStarting;
        return;
      }

      if(!_lobbyClient.IsHost)
      {
        _statusMessage = StatusWaitingForHost;
        return;
      }

      if(!_lobbyClient.Roster.AreAllOccupiedSeatsReady)
      {
        _statusMessage = StatusWaitingForReady;
        return;
      }

      if(!_config.FillEmptySeatsWithAi && _lobbyClient.Roster.OccupiedPlayerCount < ProximityGameState.MinPlayerCount)
      {
        _statusMessage = StatusWaitingForPlayers;
        return;
      }

      _statusMessage = StatusReadyToStart;
    }

    private static string FormatErrorMessage(LobbyErrorCode errorCode)
    {
      switch(errorCode)
      {
        case LobbyErrorCode.RoomFull : return "Room is already full.";
        case LobbyErrorCode.MatchAlreadyStarted : return "Match has already started.";
        case LobbyErrorCode.InvalidRoomCode : return StatusInvalidCode;
        case LobbyErrorCode.ProtocolMismatch : return "Client protocol version mismatch.";
        case LobbyErrorCode.NotHost : return "Only the room host can start the match.";
        case LobbyErrorCode.InsufficientPlayers : return "Need at least 2 players or enable AI seat-fill.";
        case LobbyErrorCode.PlayersNotReady : return StatusWaitingForReady;
        case LobbyErrorCode.SeatUnavailable : return "Requested seat is unavailable.";
        default : return StatusDefaultOnline;
      }
    }

    private void NotifyChanged() => OnStateChanged?.Invoke();
  }
}