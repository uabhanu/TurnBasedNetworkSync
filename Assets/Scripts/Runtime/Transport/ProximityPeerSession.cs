namespace Runtime.Transport
{
  using AI;
  using Commands;
  using Simulation;
  using State;
  using System;

  public sealed class ProximityPeerSession
  {
    private const uint CommandIdIncrement = 1u;
    private const uint CounterIncrement = 1u;
    private const uint InitialCommandId = 1u;
    private const uint InitialSequenceNumber = 0u;
    private const int MaxPacketsPerPoll = 64;
    private const uint MinHashDigestIntervalTicks = 1u;
    private const byte PeerIdIncrement = 1;
    private const int ZeroCount = 0;
    private const ulong ZeroHash = 0UL;
    private const int ZeroOffset = 0;
    private const uint ZeroRemainder = 0u;
    private const float ZeroSeconds = 0.0f;
    private const uint ZeroTick = 0u;

    private readonly uint _hashDigestIntervalTicks;
    private readonly byte _hostPeerId;
    private readonly byte[] _receiveBuffer;
    private readonly ProximityRollbackReconciler _reconciler;
    private readonly byte[] _sendBuffer;
    private readonly INetworkTransport _transport;

    private byte _aiSeatMask;
    private float _aiTurnDelaySeconds;
    private float _aiTurnElapsedSeconds;
    private bool _awaitingResync;
    private bool _isHost;
    private bool _isMatchActive;
    private bool _isTrackingAiTurn;
    private uint _lastBroadcastDigestTick;
    private byte _localPlayerId;
    private SessionSyncMetrics _metrics;
    private uint _nextLocalCommandId;
    private uint _nextOutboundSequenceNumber;
    private byte _remoteHoveredCellIndex = HoverPreviewPacket.ClearedCellIndex;
    private byte _remoteHoveredPlayerId = ProximityGameState.EmptyOwner;
    private ulong _trackedAiStateHash;

    public const float DefaultAiTurnDelaySeconds = 0.65f;
    public const uint DefaultHashDigestIntervalTicks = 1u;

    public ProximityRollbackReconciler Reconciler => _reconciler;
    public ProximityGameState CurrentState => _reconciler.CurrentState;
    public ulong CurrentStateHash => _reconciler.CurrentStateHash;
    public SessionSyncMetrics Metrics => _metrics;
    public byte LocalPlayerId => _localPlayerId;
    public byte HostPeerId => _hostPeerId;
    public byte AiSeatMask => _aiSeatMask;
    public float AiTurnDelaySeconds => _aiTurnDelaySeconds;
    public bool IsHost => _isHost;
    public bool IsMatchActive => _isMatchActive;
    public bool IsOnline => _transport != null && _transport.IsConnected;
    public bool IsActivePlayerAi => _isMatchActive && _reconciler.IsInitialised && _reconciler.CurrentState.MatchPhase != MatchPhase.Completed && SeatMaskUtility.IsSeatSet(_aiSeatMask , _reconciler.CurrentState.ActivePlayerId);
    public byte RemoteHoveredPlayerId => _remoteHoveredPlayerId;
    public byte RemoteHoveredCellIndex => _remoteHoveredCellIndex;
    public bool HasRemoteHoverPreview => _remoteHoveredCellIndex != HoverPreviewPacket.ClearedCellIndex;

    public float PendingAiTurnRemainingSeconds
    {
      get
      {
        if(!_isHost || !IsActivePlayerAi) { return ZeroSeconds; }

        if(!_isTrackingAiTurn || _trackedAiStateHash != _reconciler.CurrentStateHash) { return _aiTurnDelaySeconds; }

        float remaining = _aiTurnDelaySeconds - _aiTurnElapsedSeconds;
        return remaining > ZeroSeconds ? remaining : ZeroSeconds;
      }
    }

    public ProximityPeerSession(ProximityRollbackReconciler reconciler , INetworkTransport transport = null , byte hostPeerId = ProximityGameState.Player1Id , uint hashDigestIntervalTicks = DefaultHashDigestIntervalTicks , float aiTurnDelaySeconds = DefaultAiTurnDelaySeconds)
    {
      _reconciler = reconciler ?? throw new ArgumentNullException(nameof(reconciler));
      _transport = transport;
      _hostPeerId = hostPeerId;
      _hashDigestIntervalTicks = hashDigestIntervalTicks < MinHashDigestIntervalTicks ? MinHashDigestIntervalTicks : hashDigestIntervalTicks;
      _aiTurnDelaySeconds = SanitiseDelaySeconds(aiTurnDelaySeconds);
      _sendBuffer = new byte[ProximityPacketCodec.MaxPacketSize];
      _receiveBuffer = new byte[ProximityPacketCodec.MaxPacketSize];
      _localPlayerId = transport != null ? transport.LocalPeerId : ProximityGameState.Player1Id;
      _nextLocalCommandId = InitialCommandId;
    }

    public bool IsAiSeat(byte playerId) => SeatMaskUtility.IsSeatSet(_aiSeatMask , playerId);

    public void SetAiTurnDelaySeconds(float delaySeconds) => _aiTurnDelaySeconds = SanitiseDelaySeconds(delaySeconds);

    public void StartSinglePlayerMatch(uint seed , byte playerCount = ProximityGameState.DefaultPlayerCount , byte tileBudget = ProximityGameState.UnlimitedTileBudget , MatchRulesConfig rules = default)
    {
      byte aiSeatMask = SeatMaskUtility.BuildSinglePlayerAiMask(playerCount , ProximityGameState.Player1Id);
      StartOfflineMatch(seed , playerCount , tileBudget , rules , aiSeatMask);
    }

    public void StartOfflineMatch(uint seed , byte playerCount = ProximityGameState.DefaultPlayerCount , byte tileBudget = ProximityGameState.UnlimitedTileBudget , MatchRulesConfig rules = default , byte aiSeatMask = SeatMaskUtility.EmptyMask)
    {
      byte clampedPlayerCount = ProximityGameState.ClampPlayerCount(playerCount);
      ResetSessionState(isHost : true , localPlayerId : ProximityGameState.Player1Id , aiSeatMask : SeatMaskUtility.SanitiseAiMask(aiSeatMask , clampedPlayerCount , ProximityGameState.Player1Id));
      _reconciler.Initialise(seed , clampedPlayerCount , tileBudget , rules);
    }

    public bool StartHostMatch(uint seed , byte playerCount = ProximityGameState.DefaultPlayerCount , byte tileBudget = ProximityGameState.UnlimitedTileBudget , MatchRulesConfig rules = default , byte aiSeatMask = SeatMaskUtility.EmptyMask)
    {
      byte clampedPlayerCount = ProximityGameState.ClampPlayerCount(playerCount);
      MatchRulesConfig sanitisedRules = rules.Sanitised();
      byte sanitisedAiMask = SeatMaskUtility.SanitiseAiMask(aiSeatMask , clampedPlayerCount , _hostPeerId);
      ResetSessionState(isHost : true , localPlayerId : _hostPeerId , aiSeatMask : sanitisedAiMask);
      _reconciler.Initialise(seed , clampedPlayerCount , tileBudget , sanitisedRules);

      if(!IsOnline) { return true; }

      bool allHandshakesSent = true;
      byte normalisedBudget = _reconciler.CurrentState.TileBudget;

      for(byte peerId = ProximityGameState.Player1Id ; peerId <= clampedPlayerCount ; peerId += PeerIdIncrement)
      {
        if(peerId == _localPlayerId || SeatMaskUtility.IsSeatSet(_aiSeatMask , peerId)) { continue; }

        MatchHandshakePacket handshake = new()
        {
          MatchSeed = seed ,
          PlayerCount = clampedPlayerCount ,
          AssignedPlayerId = peerId ,
          TileBudget = normalisedBudget ,
          HostPlayerId = _hostPeerId ,
          RuleFlags = sanitisedRules.RuleFlags ,
          MinHoleCount = sanitisedRules.MinHoleCount ,
          MaxHoleCount = sanitisedRules.MaxHoleCount ,
          AiSeatMask = _aiSeatMask
        };

        if(!ProximityPacketCodec.TryEncodeMatchHandshake(in handshake , _sendBuffer , out int bytesWritten))
        {
          allHandshakesSent = false;
          continue;
        }

        ReadOnlySpan<byte> frame = new(_sendBuffer , ZeroOffset , bytesWritten);
        bool sent = _transport.TrySend(peerId , frame , TransportDeliveryMode.Reliable);
        allHandshakesSent = allHandshakesSent && sent;
      }

      return allHandshakesSent;
    }

    public bool TrySubmitLocalMove(byte cellIndex , out bool didRollback)
    {
      didRollback = false;

      if(!_isMatchActive || !_reconciler.IsInitialised) { return false; }

      ProximityGameState currentState = _reconciler.CurrentState;
      byte actingPlayerId = _transport == null ? currentState.ActivePlayerId : _localPlayerId;
      if(SeatMaskUtility.IsSeatSet(_aiSeatMask , actingPlayerId)) { return false; }

      PlaceTileCommand command = new() { CommandId = _nextLocalCommandId , TargetTick = currentState.SimulationTick , PlayerId = actingPlayerId , CellIndex = cellIndex , TileValue = currentState.NextTileValue };

      if(ProximityRuleset.ValidateMove(in currentState , in command) != MoveValidationResult.Valid) { return false; }

      _nextLocalCommandId += CommandIdIncrement;
      return TrySubmitLocalCommand(in command , out didRollback);
    }

    public bool TrySubmitLocalCommand(in PlaceTileCommand command , out bool didRollback)
    {
      didRollback = false;

      if(!_isMatchActive || !_reconciler.IsInitialised) { return false; }

      if(_transport != null)
      {
        if(!_transport.IsConnected || command.PlayerId != _localPlayerId) { return false; }
      }

      bool accepted = _reconciler.TrySubmitCommand(in command , out didRollback);
      if(!accepted) { return false; }

      ClearRemoteHoverPreview();

      if(_transport == null) { return true; }

      BroadcastCommandPacket(in command);
      return true;
    }

    public bool TickAi(float deltaTimeSeconds) => TickAi(deltaTimeSeconds , out _ , out _);

    public bool TickAi(float deltaTimeSeconds , out PlaceTileCommand dispatchedCommand , out bool didRollback)
    {
      dispatchedCommand = default;
      didRollback = false;

      if(!_isHost || !_isMatchActive || !_reconciler.IsInitialised)
      {
        ResetAiTurnTimer();
        return false;
      }

      if(_transport != null && !_transport.IsConnected) { return false; }

      ProximityGameState currentState = _reconciler.CurrentState;
      if(currentState.MatchPhase == MatchPhase.Completed || !SeatMaskUtility.IsSeatSet(_aiSeatMask , currentState.ActivePlayerId))
      {
        ResetAiTurnTimer();
        return false;
      }

      ulong currentHash = _reconciler.CurrentStateHash;
      if(!_isTrackingAiTurn || _trackedAiStateHash != currentHash)
      {
        _isTrackingAiTurn = true;
        _trackedAiStateHash = currentHash;
        _aiTurnElapsedSeconds = ZeroSeconds;
      }

      _aiTurnElapsedSeconds += SanitiseDelaySeconds(deltaTimeSeconds);
      if(_aiTurnElapsedSeconds < _aiTurnDelaySeconds) { return false; }

      return TryDispatchAuthoritativeAiCommand(in currentState , out dispatchedCommand , out didRollback);
    }

    public bool TryBroadcastStateHashDigest(TransportDeliveryMode deliveryMode = TransportDeliveryMode.Unreliable)
    {
      if(!_isMatchActive || !IsOnline || !_reconciler.IsInitialised) { return false; }

      StateHashDigestPacket digest = new() { SimulationTick = _reconciler.CurrentState.SimulationTick , StateHash = _reconciler.CurrentStateHash , SenderPlayerId = _localPlayerId };

      if(!ProximityPacketCodec.TryEncodeStateHashDigest(in digest , _sendBuffer , out int bytesWritten)) { return false; }

      ReadOnlySpan<byte> frame = new(_sendBuffer , ZeroOffset , bytesWritten);
      bool sent = _transport.TryBroadcast(frame , deliveryMode);
      if(sent) { _lastBroadcastDigestTick = digest.SimulationTick; }

      return sent;
    }

    public bool TrySendHoverPreview(byte cellIndex)
    {
      if(!_isMatchActive || !IsOnline || !_reconciler.IsInitialised) { return false; }

      ProximityGameState currentState = _reconciler.CurrentState;
      if(currentState.MatchPhase == MatchPhase.Completed) { return false; }

      if(currentState.ActivePlayerId != _localPlayerId || SeatMaskUtility.IsSeatSet(_aiSeatMask , _localPlayerId)) { return false; }

      if(cellIndex != HoverPreviewPacket.ClearedCellIndex && (cellIndex >= ProximityGameState.TotalCells || currentState.Owners[cellIndex] != ProximityGameState.EmptyOwner)) { return false; }

      HoverPreviewPacket packet = new() { SimulationTick = currentState.SimulationTick , SenderPlayerId = _localPlayerId , CellIndex = cellIndex };
      if(!ProximityPacketCodec.TryEncodeHoverPreview(in packet , _sendBuffer , out int bytesWritten)) { return false; }

      ReadOnlySpan<byte> frame = new(_sendBuffer , ZeroOffset , bytesWritten);
      return _transport.TryBroadcast(frame , TransportDeliveryMode.Unreliable);
    }

    public bool TryClearHoverPreview() => TrySendHoverPreview(HoverPreviewPacket.ClearedCellIndex);

    public void ClearRemoteHoverPreview()
    {
      _remoteHoveredPlayerId = ProximityGameState.EmptyOwner;
      _remoteHoveredCellIndex = HoverPreviewPacket.ClearedCellIndex;
    }

    public int Poll()
    {
      if(_transport == null || !_transport.IsConnected) { return ZeroCount; }

      _transport.Poll();

      int processedCount = ZeroCount;
      while(processedCount < MaxPacketsPerPoll && _transport.TryReceive(_receiveBuffer , out byte senderPeerId , out int bytesReceived))
      {
        ReadOnlySpan<byte> frame = new(_receiveBuffer , ZeroOffset , bytesReceived);
        ProcessIncomingFrame(senderPeerId , frame);
        processedCount++;
      }

      return processedCount;
    }

    private void ResetSessionState(bool isHost , byte localPlayerId , byte aiSeatMask)
    {
      _isHost = isHost;
      _localPlayerId = localPlayerId;
      _aiSeatMask = aiSeatMask;
      _isMatchActive = true;
      _awaitingResync = false;
      _lastBroadcastDigestTick = ZeroTick;
      _nextLocalCommandId = InitialCommandId;
      _nextOutboundSequenceNumber = InitialSequenceNumber;
      _metrics = new() { Status = SessionSyncStatus.Synchronised };
      ResetAiTurnTimer();
      ClearRemoteHoverPreview();
    }

    private void ResetAiTurnTimer()
    {
      _isTrackingAiTurn = false;
      _trackedAiStateHash = ZeroHash;
      _aiTurnElapsedSeconds = ZeroSeconds;
    }

    private bool TryDispatchAuthoritativeAiCommand(in ProximityGameState currentState , out PlaceTileCommand dispatchedCommand , out bool didRollback)
    {
      dispatchedCommand = default;
      didRollback = false;

      if(!ProximityBotEvaluator.TryBuildMoveCommand(in currentState , _nextLocalCommandId , out PlaceTileCommand command))
      {
        ResetAiTurnTimer();
        return false;
      }

      if(!_reconciler.TrySubmitCommand(in command , out didRollback))
      {
        ResetAiTurnTimer();
        return false;
      }

      _nextLocalCommandId += CommandIdIncrement;
      dispatchedCommand = command;
      ResetAiTurnTimer();
      ClearRemoteHoverPreview();

      if(_transport != null) { BroadcastCommandPacket(in command); }

      return true;
    }

    private void BroadcastCommandPacket(in PlaceTileCommand command)
    {
      _nextOutboundSequenceNumber += CounterIncrement;
      CommandPacket packet = new() { SequenceNumber = _nextOutboundSequenceNumber , Command = command };

      if(ProximityPacketCodec.TryEncodeCommand(in packet , _sendBuffer , out int bytesWritten))
      {
        ReadOnlySpan<byte> frame = new(_sendBuffer , ZeroOffset , bytesWritten);
        if(_transport.TryBroadcast(frame , TransportDeliveryMode.Reliable)) { _metrics.CommandsSent += CounterIncrement; }
      }

      TryBroadcastPeriodicDigestIfDue();
    }

    private void ProcessIncomingFrame(byte senderPeerId , ReadOnlySpan<byte> frame)
    {
      if(!ProximityPacketCodec.TryPeekHeader(frame , out PacketHeader header)) { return; }

      switch(header.Type)
      {
        case PacketType.MatchHandshake : HandleMatchHandshake(senderPeerId , frame); break;
        case PacketType.Command : HandleCommand(senderPeerId , frame); break;
        case PacketType.StateHashDigest : HandleStateHashDigest(senderPeerId , frame); break;
        case PacketType.SnapshotResync : HandleSnapshotResync(senderPeerId , frame); break;
        case PacketType.HoverPreview : HandleHoverPreview(senderPeerId , frame); break;
      }
    }

    private void HandleMatchHandshake(byte senderPeerId , ReadOnlySpan<byte> frame)
    {
      if(_isHost || senderPeerId != _hostPeerId) { return; }

      if(!ProximityPacketCodec.TryDecodeMatchHandshake(frame , out MatchHandshakePacket packet)) { return; }

      if(packet.HostPlayerId != _hostPeerId) { return; }

      byte clampedPlayerCount = ProximityGameState.ClampPlayerCount(packet.PlayerCount);
      if(packet.AssignedPlayerId < ProximityGameState.Player1Id || packet.AssignedPlayerId > clampedPlayerCount) { return; }

      if(!SeatMaskUtility.IsValidAiMask(packet.AiSeatMask , clampedPlayerCount , packet.HostPlayerId , packet.AssignedPlayerId)) { return; }

      MatchRulesConfig rules = MatchRulesConfig.FromHandshake(packet.RuleFlags , packet.MinHoleCount , packet.MaxHoleCount);
      ResetSessionState(isHost : false , localPlayerId : packet.AssignedPlayerId , aiSeatMask : packet.AiSeatMask);
      _reconciler.Initialise(packet.MatchSeed , clampedPlayerCount , packet.TileBudget , rules);
    }

    private void HandleCommand(byte senderPeerId , ReadOnlySpan<byte> frame)
    {
      if(!_isMatchActive || !_reconciler.IsInitialised) { return; }

      if(!ProximityPacketCodec.TryDecodeCommand(frame , out CommandPacket packet)) { return; }

      if(senderPeerId != _hostPeerId && packet.Command.PlayerId != senderPeerId) { return; }

      bool accepted = _reconciler.TrySubmitCommand(in packet.Command , out _);
      if(!accepted) { return; }

      ClearRemoteHoverPreview();
      _metrics.CommandsReceived += CounterIncrement;
      TryBroadcastPeriodicDigestIfDue();
    }

    private void HandleStateHashDigest(byte senderPeerId , ReadOnlySpan<byte> frame)
    {
      if(!_isMatchActive || !_reconciler.IsInitialised || senderPeerId == _localPlayerId) { return; }

      if(!ProximityPacketCodec.TryDecodeStateHashDigest(frame , out StateHashDigestPacket digest)) { return; }

      if(digest.SenderPlayerId != senderPeerId) { return; }

      uint localTick = _reconciler.CurrentState.SimulationTick;
      if(digest.SimulationTick > localTick) { return; }

      ulong expectedLocalHash;
      if(digest.SimulationTick == localTick) { expectedLocalHash = _reconciler.CurrentStateHash; }
      else
      {
        if(!_reconciler.TryGetSnapshot(digest.SimulationTick , out ProximityGameState historicalSnapshot)) { return; }

        expectedLocalHash = ProximityStateHasher.ComputeHash(in historicalSnapshot);
      }

      if(digest.StateHash == expectedLocalHash)
      {
        _metrics.VerifiedDigestCount += CounterIncrement;
        if(!_awaitingResync) { _metrics.Status = SessionSyncStatus.Synchronised; }

        return;
      }

      _metrics.DesyncCount += CounterIncrement;
      _metrics.LastDesyncTick = digest.SimulationTick;
      _metrics.LastDesyncPeerId = senderPeerId;

      if(_isHost)
      {
        _metrics.Status = SessionSyncStatus.DesyncDetected;
        TrySendAuthoritativeSnapshot(senderPeerId);
      }
      else if(senderPeerId == _hostPeerId)
      {
        _metrics.Status = SessionSyncStatus.AwaitingResync;
        if(!_awaitingResync)
        {
          _awaitingResync = true;
          TrySendStateHashDigest(_hostPeerId , TransportDeliveryMode.Reliable);
        }
      }
    }

    private void HandleSnapshotResync(byte senderPeerId , ReadOnlySpan<byte> frame)
    {
      if(_isHost || senderPeerId != _hostPeerId) { return; }

      if(!ProximityPacketCodec.TryDecodeSnapshotResync(frame , out SnapshotResyncPacket packet)) { return; }

      if(packet.State.SimulationTick != packet.AuthoritativeTick) { return; }

      if(packet.State.ComputeStateHash() != packet.StateHash) { return; }

      _reconciler.ApplyAuthoritativeSnapshot(in packet.State);
      _metrics.SnapshotsApplied += CounterIncrement;
      _awaitingResync = false;
      _metrics.Status = SessionSyncStatus.Synchronised;
      _lastBroadcastDigestTick = packet.AuthoritativeTick;
      ResetAiTurnTimer();
      ClearRemoteHoverPreview();

      TrySendStateHashDigest(_hostPeerId , TransportDeliveryMode.Reliable);
    }

    private void HandleHoverPreview(byte senderPeerId , ReadOnlySpan<byte> frame)
    {
      if(!_isMatchActive || !_reconciler.IsInitialised || senderPeerId == _localPlayerId) { return; }

      if(!ProximityPacketCodec.TryDecodeHoverPreview(frame , out HoverPreviewPacket packet)) { return; }

      if(packet.SenderPlayerId != senderPeerId) { return; }

      ProximityGameState currentState = _reconciler.CurrentState;
      if(currentState.MatchPhase == MatchPhase.Completed || packet.SimulationTick != currentState.SimulationTick) { return; }

      if(packet.SenderPlayerId != currentState.ActivePlayerId || SeatMaskUtility.IsSeatSet(_aiSeatMask , packet.SenderPlayerId)) { return; }

      if(packet.CellIndex == HoverPreviewPacket.ClearedCellIndex)
      {
        ClearRemoteHoverPreview();
        return;
      }

      if(packet.CellIndex >= ProximityGameState.TotalCells || currentState.Owners[packet.CellIndex] != ProximityGameState.EmptyOwner) { return; }

      _remoteHoveredPlayerId = packet.SenderPlayerId;
      _remoteHoveredCellIndex = packet.CellIndex;
    }

    private void TryBroadcastPeriodicDigestIfDue()
    {
      uint currentTick = _reconciler.CurrentState.SimulationTick;
      if(currentTick == ZeroTick || currentTick == _lastBroadcastDigestTick || currentTick % _hashDigestIntervalTicks != ZeroRemainder) { return; }

      TryBroadcastStateHashDigest(TransportDeliveryMode.Unreliable);
    }

    private bool TrySendStateHashDigest(byte targetPeerId , TransportDeliveryMode deliveryMode)
    {
      if(!IsOnline) { return false; }

      StateHashDigestPacket digest = new() { SimulationTick = _reconciler.CurrentState.SimulationTick , StateHash = _reconciler.CurrentStateHash , SenderPlayerId = _localPlayerId };

      if(!ProximityPacketCodec.TryEncodeStateHashDigest(in digest , _sendBuffer , out int bytesWritten)) { return false; }

      ReadOnlySpan<byte> frame = new(_sendBuffer , ZeroOffset , bytesWritten);
      return _transport.TrySend(targetPeerId , frame , deliveryMode);
    }

    private bool TrySendAuthoritativeSnapshot(byte targetPeerId)
    {
      if(!IsOnline) { return false; }

      SnapshotResyncPacket resync = new() { AuthoritativeTick = _reconciler.CurrentState.SimulationTick , StateHash = _reconciler.CurrentStateHash , State = _reconciler.CurrentState };

      if(!ProximityPacketCodec.TryEncodeSnapshotResync(in resync , _sendBuffer , out int bytesWritten)) { return false; }

      ReadOnlySpan<byte> frame = new(_sendBuffer , ZeroOffset , bytesWritten);
      bool sent = _transport.TrySend(targetPeerId , frame , TransportDeliveryMode.Reliable);
      if(sent) { _metrics.SnapshotsSent += CounterIncrement; }

      return sent;
    }

    private static float SanitiseDelaySeconds(float delaySeconds) => !float.IsNaN(delaySeconds) && !float.IsInfinity(delaySeconds) && delaySeconds > ZeroSeconds ? delaySeconds : ZeroSeconds;
  }
}