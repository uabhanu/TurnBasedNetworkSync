namespace Tests.Editor.Lobby
{
  using Runtime.Lobby;
  using Runtime.State;
  using Runtime.Transport;
  using System;

  internal sealed class InMemoryRoomRelayHub
  {
    private const int AutoMaxMessageSize = 0;
    private const int InvalidIndex = -1;
    private const int MaxConnectionsPerRoom = 8;
    private const int MaxRoomCount = 4;
    private const int NextCharOffset = 1;
    private const byte PeerIdIndexOffset = 1;
    private const string RoomPathSegment = "/room/";
    private const string SecureWebSocketPrefix = "wss://";
    private const int StartIndex = 0;
    private const byte UnassignedSeatId = 0;
    private const string WebSocketPrefix = "ws://";
    private const int ZeroCount = 0;
    private const byte ZeroMask = 0;
    private const int ZeroOffset = 0;

    private readonly byte[] _controlScratch;
    private readonly RoomState[] _rooms;

    public InMemoryRoomRelayHub()
    {
      _controlScratch = new byte[LobbyPacketCodec.MaxControlFrameSize];
      _rooms = new RoomState[MaxRoomCount];
      for(int i = StartIndex ; i < MaxRoomCount ; i++) { _rooms[i] = new(); }
    }

    public FakeRoomWebSocketClient CreateClient(int maxMessageSize = AutoMaxMessageSize , int queueCapacity = FakeRoomWebSocketClient.DefaultQueueCapacity)
    {
      int resolvedSize = maxMessageSize < WebSocketNetworkTransport.DefaultMaxFrameSize ? WebSocketNetworkTransport.DefaultMaxFrameSize : maxMessageSize;
      return new(this , resolvedSize , queueCapacity);
    }

    internal bool TryAttachClient(FakeRoomWebSocketClient client , string uri , out int roomSlotIndex)
    {
      roomSlotIndex = InvalidIndex;

      if(string.IsNullOrWhiteSpace(uri)) { return false; }

      ReadOnlySpan<char> uriSpan = uri.AsSpan();
      bool validScheme = uriSpan.StartsWith(WebSocketPrefix.AsSpan() , StringComparison.OrdinalIgnoreCase) || uriSpan.StartsWith(SecureWebSocketPrefix.AsSpan() , StringComparison.OrdinalIgnoreCase);
      if(!validScheme) { return false; }

      int markerIndex = uriSpan.IndexOf(RoomPathSegment.AsSpan() , StringComparison.OrdinalIgnoreCase);
      if(markerIndex == InvalidIndex) { return false; }

      ReadOnlySpan<char> rawCode = uriSpan.Slice(markerIndex + RoomPathSegment.Length);
      Span<char> normalisedCode = stackalloc char[RoomCodeUtility.RoomCodeLength];
      if(!RoomCodeUtility.TryNormalise(rawCode , normalisedCode)) { return false; }

      int slotIndex = FindOrAllocateRoomSlot(normalisedCode);
      if(slotIndex == InvalidIndex) { return false; }

      RoomState room = _rooms[slotIndex];
      for(int i = StartIndex ; i < MaxConnectionsPerRoom ; i++)
      {
        if(room.Connections[i] != null) { continue; }

        room.Connections[i] = client;
        roomSlotIndex = slotIndex;
        return true;
      }

      return false;
    }

    internal void DetachClient(FakeRoomWebSocketClient client , int roomSlotIndex)
    {
      if(roomSlotIndex < StartIndex || roomSlotIndex >= MaxRoomCount) { return; }

      RoomState room = _rooms[roomSlotIndex];
      byte departedSeat = client.AssignedSeatId;

      for(int i = StartIndex ; i < MaxConnectionsPerRoom ; i++)
      {
        if(room.Connections[i] == client)
        {
          room.Connections[i] = null;
          break;
        }
      }

      if(departedSeat >= ProximityGameState.Player1Id && departedSeat <= ProximityGameState.MaxPlayerCount && room.Seats[departedSeat - PeerIdIndexOffset] == client) { room.Seats[departedSeat - PeerIdIndexOffset] = null; }

      int remainingSeated = CountSeatedPeers(room);
      if(remainingSeated == ZeroCount)
      {
        if(room.Phase != LobbyRoomPhase.InMatch) { room.Reset(); }

        return;
      }

      if(room.Phase == LobbyRoomPhase.WaitingForPlayers && room.HostPeerId == departedSeat) { room.HostPeerId = FindLowestSeatedPeerId(room); }

      if(room.Phase == LobbyRoomPhase.WaitingForPlayers) { BroadcastRoster(room); }
    }

    internal bool TryHandleClientFrame(FakeRoomWebSocketClient sender , int roomSlotIndex , ReadOnlySpan<byte> frame)
    {
      if(roomSlotIndex < StartIndex || roomSlotIndex >= MaxRoomCount) { return false; }

      RoomState room = _rooms[roomSlotIndex];

      if(frame[ZeroOffset] == LobbyPacketCodec.ControlChannelSenderId) { return HandleControlFrame(sender , room , frame); }

      return HandleGameRelayFrame(sender , room , frame);
    }

    private int FindOrAllocateRoomSlot(ReadOnlySpan<char> normalisedCode)
    {
      int freeSlot = InvalidIndex;

      for(int i = StartIndex ; i < MaxRoomCount ; i++)
      {
        RoomState candidate = _rooms[i];
        if(candidate.IsActive)
        {
          if(candidate.MatchesCode(normalisedCode)) { return i; }
        }
        else if(freeSlot == InvalidIndex) { freeSlot = i; }
      }

      if(freeSlot != InvalidIndex) { _rooms[freeSlot].Activate(normalisedCode); }

      return freeSlot;
    }

    private bool HandleControlFrame(FakeRoomWebSocketClient sender , RoomState room , ReadOnlySpan<byte> frame)
    {
      if(!LobbyPacketCodec.TryPeekMessageType(frame , out LobbyMessageType messageType)) { return false; }

      switch(messageType)
      {
        case LobbyMessageType.JoinRoom : return HandleJoinRoom(sender , room , frame);

        case LobbyMessageType.RejoinSeat : return HandleRejoinSeat(sender , room , frame);

        case LobbyMessageType.SetReady : return HandleSetReady(sender , room , frame);

        case LobbyMessageType.MatchHandshake : return HandleMatchHandshake(sender , room , frame);

        default : return false;
      }
    }

    private bool HandleJoinRoom(FakeRoomWebSocketClient sender , RoomState room , ReadOnlySpan<byte> frame)
    {
      if(!LobbyPacketCodec.TryDecodeJoinRoom(frame , out byte requestedPlayers , out byte protocolVersion))
      {
        SendError(sender , LobbyErrorCode.ProtocolMismatch);
        return true;
      }

      if(protocolVersion != PacketHeader.CurrentProtocolVersion)
      {
        SendError(sender , LobbyErrorCode.ProtocolMismatch);
        return true;
      }

      if(room.Phase == LobbyRoomPhase.InMatch)
      {
        SendError(sender , LobbyErrorCode.MatchAlreadyStarted);
        return true;
      }

      if(sender.AssignedSeatId >= ProximityGameState.Player1Id && sender.AssignedSeatId <= ProximityGameState.MaxPlayerCount)
      {
        BroadcastRoster(room);
        return true;
      }

      if(CountSeatedPeers(room) == ZeroCount)
      {
        room.MaxPlayers = requestedPlayers;
        room.Phase = LobbyRoomPhase.WaitingForPlayers;
        room.AiSeatMask = ZeroMask;
      }

      byte assignedSeat = UnassignedSeatId;
      for(byte seat = ProximityGameState.Player1Id ; seat <= room.MaxPlayers ; seat++)
      {
        if(room.Seats[seat - PeerIdIndexOffset] == null)
        {
          assignedSeat = seat;
          break;
        }
      }

      if(assignedSeat == UnassignedSeatId)
      {
        SendError(sender , LobbyErrorCode.RoomFull);
        return true;
      }

      room.Seats[assignedSeat - PeerIdIndexOffset] = sender;
      sender.AssignedSeatId = assignedSeat;
      sender.IsReady = false;

      if(room.HostPeerId == UnassignedSeatId || room.Seats[room.HostPeerId - PeerIdIndexOffset] == null) { room.HostPeerId = assignedSeat; }

      BroadcastRoster(room);
      return true;
    }

    private bool HandleRejoinSeat(FakeRoomWebSocketClient sender , RoomState room , ReadOnlySpan<byte> frame)
    {
      if(!LobbyPacketCodec.TryDecodeRejoinSeat(frame , out byte requestedSeat , out byte protocolVersion))
      {
        SendError(sender , LobbyErrorCode.ProtocolMismatch);
        return true;
      }

      if(protocolVersion != PacketHeader.CurrentProtocolVersion)
      {
        SendError(sender , LobbyErrorCode.ProtocolMismatch);
        return true;
      }

      if(room.Phase != LobbyRoomPhase.InMatch || requestedSeat < ProximityGameState.Player1Id || requestedSeat > room.MaxPlayers || SeatMaskUtility.IsSeatSet(room.AiSeatMask , requestedSeat))
      {
        SendError(sender , LobbyErrorCode.SeatUnavailable);
        return true;
      }

      FakeRoomWebSocketClient existingOccupant = room.Seats[requestedSeat - PeerIdIndexOffset];
      if(existingOccupant != null && existingOccupant != sender && existingOccupant.IsConnected)
      {
        SendError(sender , LobbyErrorCode.SeatUnavailable);
        return true;
      }

      room.Seats[requestedSeat - PeerIdIndexOffset] = sender;
      sender.AssignedSeatId = requestedSeat;
      sender.IsReady = true;

      RoomRejoinAck ack = new() { AssignedPeerId = requestedSeat , HostPeerId = room.HostPeerId , MaxPlayerCount = room.MaxPlayers , Phase = room.Phase };

      if(LobbyPacketCodec.TryEncodeRejoinAck(in ack , _controlScratch , out int bytesWritten)) { sender.TryEnqueueInbound(new ReadOnlySpan<byte>(_controlScratch , ZeroOffset , bytesWritten)); }

      return true;
    }

    private bool HandleSetReady(FakeRoomWebSocketClient sender , RoomState room , ReadOnlySpan<byte> frame)
    {
      if(sender.AssignedSeatId == UnassignedSeatId || room.Phase != LobbyRoomPhase.WaitingForPlayers) { return false; }

      if(!LobbyPacketCodec.TryDecodeSetReady(frame , out bool isReady)) { return false; }

      sender.IsReady = isReady;
      BroadcastRoster(room);
      return true;
    }

    private bool HandleMatchHandshake(FakeRoomWebSocketClient sender , RoomState room , ReadOnlySpan<byte> frame)
    {
      if(sender.AssignedSeatId == UnassignedSeatId) { return false; }

      if(sender.AssignedSeatId != room.HostPeerId)
      {
        SendError(sender , LobbyErrorCode.NotHost);
        return true;
      }

      if(!LobbyPacketCodec.TryDecodeMatchHandshake(frame , out MatchHandshakePacket packet)) { return false; }

      if(packet.PlayerCount < ProximityGameState.MinPlayerCount || packet.PlayerCount > room.MaxPlayers)
      {
        SendError(sender , LobbyErrorCode.SeatUnavailable);
        return true;
      }

      byte occupiedMask = ComputeOccupiedMask(room);
      byte validSeatsMask = SeatMaskUtility.CreateAllSeatsMask(packet.PlayerCount);
      if((packet.AiSeatMask & ~validSeatsMask) != ZeroMask || (packet.AiSeatMask & occupiedMask) != ZeroMask)
      {
        SendError(sender , LobbyErrorCode.SeatUnavailable);
        return true;
      }

      int totalParticipants = CountSeatedPeers(room) + SeatMaskUtility.CountSeats(packet.AiSeatMask , packet.PlayerCount);
      if(totalParticipants < ProximityGameState.MinPlayerCount)
      {
        SendError(sender , LobbyErrorCode.InsufficientPlayers);
        return true;
      }

      room.Phase = LobbyRoomPhase.InMatch;
      room.AiSeatMask = packet.AiSeatMask;

      for(byte seat = ProximityGameState.Player1Id ; seat <= ProximityGameState.MaxPlayerCount ; seat++)
      {
        FakeRoomWebSocketClient recipient = room.Seats[seat - PeerIdIndexOffset];
        if(recipient == null || !recipient.IsConnected) { continue; }

        MatchHandshakePacket personalised = packet;
        personalised.AssignedPlayerId = seat;

        if(LobbyPacketCodec.TryEncodeMatchHandshake(in personalised , _controlScratch , out int bytesWritten)) { recipient.TryEnqueueInbound(new ReadOnlySpan<byte>(_controlScratch , ZeroOffset , bytesWritten)); }
      }

      return true;
    }

    private static bool HandleGameRelayFrame(FakeRoomWebSocketClient sender , RoomState room , ReadOnlySpan<byte> frame)
    {
      if(sender.AssignedSeatId == UnassignedSeatId || !RelayFrameHeader.TryReadFrom(frame , out RelayFrameHeader header)) { return false; }

      if(header.SenderPeerId != sender.AssignedSeatId) { return false; }

      if(header.TargetPeerId == RelayFrameHeader.BroadcastTargetPeerId)
      {
        bool deliveredToAny = false;
        bool allSucceeded = true;

        for(int i = StartIndex ; i < ProximityGameState.MaxPlayerCount ; i++)
        {
          FakeRoomWebSocketClient target = room.Seats[i];
          if(target == null || !target.IsConnected || target == sender) { continue; }

          bool enqueued = target.TryEnqueueInbound(frame);
          deliveredToAny = deliveredToAny || enqueued;
          allSucceeded = allSucceeded && enqueued;
        }

        return (deliveredToAny || room.AiSeatMask != ZeroMask) && allSucceeded;
      }

      if(header.TargetPeerId < ProximityGameState.Player1Id || header.TargetPeerId > ProximityGameState.MaxPlayerCount || header.TargetPeerId == sender.AssignedSeatId) { return false; }

      FakeRoomWebSocketClient unicastTarget = room.Seats[header.TargetPeerId - PeerIdIndexOffset];
      return unicastTarget != null && unicastTarget.IsConnected && unicastTarget.TryEnqueueInbound(frame);
    }

    private void BroadcastRoster(RoomState room)
    {
      byte occupiedMask = ZeroMask;
      byte readyMask = ZeroMask;

      for(byte seat = ProximityGameState.Player1Id ; seat <= ProximityGameState.MaxPlayerCount ; seat++)
      {
        FakeRoomWebSocketClient occupant = room.Seats[seat - PeerIdIndexOffset];
        if(occupant == null || !occupant.IsConnected) { continue; }

        byte bit = RoomSeatRoster.CreateSeatBit(seat);
        occupiedMask |= bit;
        if(occupant.IsReady) { readyMask |= bit; }
      }

      for(byte seat = ProximityGameState.Player1Id ; seat <= ProximityGameState.MaxPlayerCount ; seat++)
      {
        FakeRoomWebSocketClient recipient = room.Seats[seat - PeerIdIndexOffset];
        if(recipient == null || !recipient.IsConnected) { continue; }

        RoomSeatRoster roster = new() { AssignedPeerId = seat , HostPeerId = room.HostPeerId , MaxPlayerCount = room.MaxPlayers , OccupiedSeatMask = occupiedMask , ReadySeatMask = readyMask , Phase = room.Phase };

        if(LobbyPacketCodec.TryEncodeSeatRoster(in roster , _controlScratch , out int bytesWritten)) { recipient.TryEnqueueInbound(new ReadOnlySpan<byte>(_controlScratch , ZeroOffset , bytesWritten)); }
      }
    }

    private void SendError(FakeRoomWebSocketClient target , LobbyErrorCode errorCode)
    {
      if(LobbyPacketCodec.TryEncodeRoomError(errorCode , _controlScratch , out int bytesWritten)) { target.TryEnqueueInbound(new ReadOnlySpan<byte>(_controlScratch , ZeroOffset , bytesWritten)); }
    }

    private static byte ComputeOccupiedMask(RoomState room)
    {
      byte occupiedMask = ZeroMask;
      for(byte seat = ProximityGameState.Player1Id ; seat <= ProximityGameState.MaxPlayerCount ; seat++)
      {
        FakeRoomWebSocketClient occupant = room.Seats[seat - PeerIdIndexOffset];
        if(occupant != null && occupant.IsConnected) { occupiedMask |= SeatMaskUtility.CreateSeatBit(seat); }
      }

      return occupiedMask;
    }

    private static int CountSeatedPeers(RoomState room)
    {
      int count = ZeroCount;
      for(int i = StartIndex ; i < ProximityGameState.MaxPlayerCount ; i++)
      {
        if(room.Seats[i] != null) { count += NextCharOffset; }
      }

      return count;
    }

    private static byte FindLowestSeatedPeerId(RoomState room)
    {
      for(byte seat = ProximityGameState.Player1Id ; seat <= ProximityGameState.MaxPlayerCount ; seat++)
      {
        if(room.Seats[seat - PeerIdIndexOffset] != null) { return seat; }
      }

      return UnassignedSeatId;
    }

    private sealed class RoomState
    {
      public readonly char[] Code = new char[RoomCodeUtility.RoomCodeLength];
      public readonly FakeRoomWebSocketClient[] Connections = new FakeRoomWebSocketClient[MaxConnectionsPerRoom];
      public readonly FakeRoomWebSocketClient[] Seats = new FakeRoomWebSocketClient[ProximityGameState.MaxPlayerCount];

      public byte AiSeatMask;
      public byte HostPeerId;
      public bool IsActive;
      public byte MaxPlayers;
      public LobbyRoomPhase Phase;

      public void Activate(ReadOnlySpan<char> normalisedCode)
      {
        normalisedCode.CopyTo(Code);
        IsActive = true;
        AiSeatMask = ZeroMask;
        HostPeerId = UnassignedSeatId;
        MaxPlayers = ProximityGameState.MaxPlayerCount;
        Phase = LobbyRoomPhase.WaitingForPlayers;
      }

      public bool MatchesCode(ReadOnlySpan<char> normalisedCode)
      {
        for(int i = StartIndex ; i < RoomCodeUtility.RoomCodeLength ; i++)
        {
          if(Code[i] != normalisedCode[i]) { return false; }
        }

        return true;
      }

      public void Reset()
      {
        IsActive = false;
        AiSeatMask = ZeroMask;
        HostPeerId = UnassignedSeatId;
        MaxPlayers = ProximityGameState.MaxPlayerCount;
        Phase = LobbyRoomPhase.Disconnected;
        Array.Clear(Connections , StartIndex , Connections.Length);
        Array.Clear(Seats , StartIndex , Seats.Length);
      }
    }
  }
}