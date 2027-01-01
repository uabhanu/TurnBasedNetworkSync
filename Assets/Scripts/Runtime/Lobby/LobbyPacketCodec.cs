namespace Runtime.Lobby
{
  using State;
  using System;
  using System.Buffers.Binary;
  using System.Text;
  using Transport;

  public static class LobbyPacketCodec
  {
    private const int AssignedPeerOffset = 2;
    private const int DisplayNameLengthByteSize = 1;
    private const int DisplayNameLengthOffset = 2;
    private const int ErrorCodeOffset = 2;
    private const byte FalseByte = 0;
    private const int HandshakeAiSeatMaskOffset = 13;
    private const int HandshakeAssignedPeerOffset = 7;
    private const int HandshakeHostPeerOffset = 9;
    private const int HandshakeMaxHoleCountOffset = 12;
    private const int HandshakeMinHoleCountOffset = 11;
    private const int HandshakePlayerCountOffset = 6;
    private const int HandshakeRuleFlagsOffset = 10;
    private const int HandshakeSeedByteSize = 4;
    private const int HandshakeSeedOffset = 2;
    private const int HandshakeTileBudgetOffset = 8;
    private const int HostPeerOffset = 3;
    private const int JoinProtocolVersionOffset = 3;
    private const int JoinRequestedPlayerCountOffset = 2;
    private const byte MaxErrorCodeValue = (byte)LobbyErrorCode.SeatUnavailable;
    private const byte MaxMessageTypeValue = (byte)LobbyMessageType.SeatProfiles;
    private const byte MaxPhaseValue = (byte)LobbyRoomPhase.Closed;
    private const int MaxPlayerCountOffset = 4;
    private const byte MaxReadyByteValue = 1;
    private const byte MaxSeatMask = 0x0F;
    private const int MessageTypeOffset = 1;
    private const int OccupiedMaskOffset = 5;
    private const int PhaseOffset = 7;
    private const int ReadyByteOffset = 2;
    private const int ReadyMaskOffset = 6;
    private const int RejoinAckAssignedPeerOffset = 2;
    private const int RejoinAckHostPeerOffset = 3;
    private const int RejoinAckMaxPlayerCountOffset = 4;
    private const int RejoinAckPhaseOffset = 5;
    private const int RejoinProtocolVersionOffset = 3;
    private const int RejoinSeatIdOffset = 2;
    private const int SenderChannelOffset = 0;
    private const int StartIndex = 0;
    private const byte TrueByte = 1;
    private const byte UnassignedPeerId = 0;
    private const int ZeroBytes = 0;
    private const byte ZeroProtocolVersion = 0;
    private const byte ZeroTileBudget = 0;

    public const byte ControlChannelSenderId = 0;
    public const int HeaderByteSize = 2;
    public const int JoinRoomFrameSize = 4;
    public const int MatchHandshakeFrameSize = 14;
    public const int MaxControlFrameSize = 128;
    public const int RejoinAckFrameSize = 6;
    public const int RejoinSeatFrameSize = 4;
    public const int RoomErrorFrameSize = 3;
    public const int SeatProfilesMaxFrameSize = HeaderByteSize + (ProximityGameState.MaxPlayerCount * (DisplayNameLengthByteSize + PlayerDisplayNameUtility.MaxDisplayNameByteLength));
    public const int SeatProfilesMinFrameSize = HeaderByteSize + ProximityGameState.MaxPlayerCount;
    public const int SeatRosterFrameSize = 8;
    public const int SetDisplayNameHeaderSize = 3;
    public const int SetDisplayNameMaxFrameSize = SetDisplayNameHeaderSize + PlayerDisplayNameUtility.MaxDisplayNameByteLength;
    public const int SetReadyFrameSize = 3;

    public static bool TryPeekMessageType(ReadOnlySpan<byte> source , out LobbyMessageType messageType)
    {
      messageType = LobbyMessageType.None;

      if(source.Length < HeaderByteSize || source[SenderChannelOffset] != ControlChannelSenderId) { return false; }

      byte rawType = source[MessageTypeOffset];
      if(rawType == (byte)LobbyMessageType.None || rawType > MaxMessageTypeValue) { return false; }

      messageType = (LobbyMessageType)rawType;
      return true;
    }

    public static bool TryEncodeJoinRoom(byte requestedPlayerCount , byte protocolVersion , Span<byte> destination , out int bytesWritten)
    {
      bytesWritten = ZeroBytes;

      if(destination.Length < JoinRoomFrameSize || requestedPlayerCount < ProximityGameState.MinPlayerCount || requestedPlayerCount > ProximityGameState.MaxPlayerCount || protocolVersion == ZeroProtocolVersion) { return false; }

      destination[SenderChannelOffset] = ControlChannelSenderId;
      destination[MessageTypeOffset] = (byte)LobbyMessageType.JoinRoom;
      destination[JoinRequestedPlayerCountOffset] = requestedPlayerCount;
      destination[JoinProtocolVersionOffset] = protocolVersion;
      bytesWritten = JoinRoomFrameSize;
      return true;
    }

    public static bool TryDecodeJoinRoom(ReadOnlySpan<byte> source , out byte requestedPlayerCount , out byte protocolVersion)
    {
      requestedPlayerCount = ZeroProtocolVersion;
      protocolVersion = ZeroProtocolVersion;

      if(source.Length < JoinRoomFrameSize || !TryPeekMessageType(source , out LobbyMessageType messageType) || messageType != LobbyMessageType.JoinRoom) { return false; }

      byte rawPlayers = source[JoinRequestedPlayerCountOffset];
      byte rawProtocol = source[JoinProtocolVersionOffset];
      if(rawPlayers < ProximityGameState.MinPlayerCount || rawPlayers > ProximityGameState.MaxPlayerCount || rawProtocol == ZeroProtocolVersion) { return false; }

      requestedPlayerCount = rawPlayers;
      protocolVersion = rawProtocol;
      return true;
    }

    public static bool TryEncodeSeatRoster(in RoomSeatRoster roster , Span<byte> destination , out int bytesWritten)
    {
      bytesWritten = ZeroBytes;

      if(destination.Length < SeatRosterFrameSize || !IsValidRoster(in roster)) { return false; }

      destination[SenderChannelOffset] = ControlChannelSenderId;
      destination[MessageTypeOffset] = (byte)LobbyMessageType.SeatRoster;
      destination[AssignedPeerOffset] = roster.AssignedPeerId;
      destination[HostPeerOffset] = roster.HostPeerId;
      destination[MaxPlayerCountOffset] = roster.MaxPlayerCount;
      destination[OccupiedMaskOffset] = roster.OccupiedSeatMask;
      destination[ReadyMaskOffset] = roster.ReadySeatMask;
      destination[PhaseOffset] = (byte)roster.Phase;
      bytesWritten = SeatRosterFrameSize;
      return true;
    }

    public static bool TryDecodeSeatRoster(ReadOnlySpan<byte> source , out RoomSeatRoster roster)
    {
      roster = default;

      if(source.Length < SeatRosterFrameSize || !TryPeekMessageType(source , out LobbyMessageType messageType) || messageType != LobbyMessageType.SeatRoster) { return false; }

      byte rawPhase = source[PhaseOffset];
      if(rawPhase > MaxPhaseValue) { return false; }

      RoomSeatRoster candidate = new() { AssignedPeerId = source[AssignedPeerOffset] , HostPeerId = source[HostPeerOffset] , MaxPlayerCount = source[MaxPlayerCountOffset] , OccupiedSeatMask = source[OccupiedMaskOffset] , ReadySeatMask = source[ReadyMaskOffset] , Phase = (LobbyRoomPhase)rawPhase };

      if(!IsValidRoster(in candidate)) { return false; }

      roster = candidate;
      return true;
    }

    public static bool TryEncodeSetReady(bool isReady , Span<byte> destination , out int bytesWritten)
    {
      bytesWritten = ZeroBytes;

      if(destination.Length < SetReadyFrameSize) { return false; }

      destination[SenderChannelOffset] = ControlChannelSenderId;
      destination[MessageTypeOffset] = (byte)LobbyMessageType.SetReady;
      destination[ReadyByteOffset] = isReady ? TrueByte : FalseByte;
      bytesWritten = SetReadyFrameSize;
      return true;
    }

    public static bool TryDecodeSetReady(ReadOnlySpan<byte> source , out bool isReady)
    {
      isReady = false;

      if(source.Length < SetReadyFrameSize || !TryPeekMessageType(source , out LobbyMessageType messageType) || messageType != LobbyMessageType.SetReady) { return false; }

      byte rawReady = source[ReadyByteOffset];
      if(rawReady > MaxReadyByteValue) { return false; }

      isReady = rawReady == TrueByte;
      return true;
    }

    public static bool TryEncodeMatchHandshake(in MatchHandshakePacket packet , Span<byte> destination , out int bytesWritten)
    {
      bytesWritten = ZeroBytes;

      if(destination.Length < MatchHandshakeFrameSize || !IsValidHandshake(in packet)) { return false; }

      destination[SenderChannelOffset] = ControlChannelSenderId;
      destination[MessageTypeOffset] = (byte)LobbyMessageType.MatchHandshake;
      BinaryPrimitives.WriteUInt32LittleEndian(destination.Slice(HandshakeSeedOffset , HandshakeSeedByteSize) , packet.MatchSeed);
      destination[HandshakePlayerCountOffset] = packet.PlayerCount;
      destination[HandshakeAssignedPeerOffset] = packet.AssignedPlayerId;
      destination[HandshakeTileBudgetOffset] = packet.TileBudget;
      destination[HandshakeHostPeerOffset] = packet.HostPlayerId;
      destination[HandshakeRuleFlagsOffset] = (byte)packet.RuleFlags;
      destination[HandshakeMinHoleCountOffset] = packet.MinHoleCount;
      destination[HandshakeMaxHoleCountOffset] = packet.MaxHoleCount;
      destination[HandshakeAiSeatMaskOffset] = packet.AiSeatMask;
      bytesWritten = MatchHandshakeFrameSize;
      return true;
    }

    public static bool TryDecodeMatchHandshake(ReadOnlySpan<byte> source , out MatchHandshakePacket packet)
    {
      packet = default;

      if(source.Length < MatchHandshakeFrameSize || !TryPeekMessageType(source , out LobbyMessageType messageType) || messageType != LobbyMessageType.MatchHandshake) { return false; }

      MatchHandshakePacket candidate = new()
      {
        MatchSeed = BinaryPrimitives.ReadUInt32LittleEndian(source.Slice(HandshakeSeedOffset , HandshakeSeedByteSize)) ,
        PlayerCount = source[HandshakePlayerCountOffset] ,
        AssignedPlayerId = source[HandshakeAssignedPeerOffset] ,
        TileBudget = source[HandshakeTileBudgetOffset] ,
        HostPlayerId = source[HandshakeHostPeerOffset] ,
        RuleFlags = (MatchRuleFlags)source[HandshakeRuleFlagsOffset] ,
        MinHoleCount = source[HandshakeMinHoleCountOffset] ,
        MaxHoleCount = source[HandshakeMaxHoleCountOffset] ,
        AiSeatMask = source[HandshakeAiSeatMaskOffset]
      };

      if(!IsValidHandshake(in candidate)) { return false; }

      packet = candidate;
      return true;
    }

    public static bool TryEncodeRoomError(LobbyErrorCode errorCode , Span<byte> destination , out int bytesWritten)
    {
      bytesWritten = ZeroBytes;

      if(destination.Length < RoomErrorFrameSize || errorCode == LobbyErrorCode.None || (byte)errorCode > MaxErrorCodeValue) { return false; }

      destination[SenderChannelOffset] = ControlChannelSenderId;
      destination[MessageTypeOffset] = (byte)LobbyMessageType.RoomError;
      destination[ErrorCodeOffset] = (byte)errorCode;
      bytesWritten = RoomErrorFrameSize;
      return true;
    }

    public static bool TryDecodeRoomError(ReadOnlySpan<byte> source , out LobbyErrorCode errorCode)
    {
      errorCode = LobbyErrorCode.None;

      if(source.Length < RoomErrorFrameSize || !TryPeekMessageType(source , out LobbyMessageType messageType) || messageType != LobbyMessageType.RoomError) { return false; }

      byte rawError = source[ErrorCodeOffset];
      if(rawError == (byte)LobbyErrorCode.None || rawError > MaxErrorCodeValue) { return false; }

      errorCode = (LobbyErrorCode)rawError;
      return true;
    }

    public static bool TryEncodeRejoinSeat(byte seatId , byte protocolVersion , Span<byte> destination , out int bytesWritten)
    {
      bytesWritten = ZeroBytes;

      if(destination.Length < RejoinSeatFrameSize || seatId < ProximityGameState.Player1Id || seatId > ProximityGameState.MaxPlayerCount || protocolVersion == ZeroProtocolVersion) { return false; }

      destination[SenderChannelOffset] = ControlChannelSenderId;
      destination[MessageTypeOffset] = (byte)LobbyMessageType.RejoinSeat;
      destination[RejoinSeatIdOffset] = seatId;
      destination[RejoinProtocolVersionOffset] = protocolVersion;
      bytesWritten = RejoinSeatFrameSize;
      return true;
    }

    public static bool TryDecodeRejoinSeat(ReadOnlySpan<byte> source , out byte seatId , out byte protocolVersion)
    {
      seatId = UnassignedPeerId;
      protocolVersion = ZeroProtocolVersion;

      if(source.Length < RejoinSeatFrameSize || !TryPeekMessageType(source , out LobbyMessageType messageType) || messageType != LobbyMessageType.RejoinSeat) { return false; }

      byte rawSeat = source[RejoinSeatIdOffset];
      byte rawProtocol = source[RejoinProtocolVersionOffset];
      if(rawSeat < ProximityGameState.Player1Id || rawSeat > ProximityGameState.MaxPlayerCount || rawProtocol == ZeroProtocolVersion) { return false; }

      seatId = rawSeat;
      protocolVersion = rawProtocol;
      return true;
    }

    public static bool TryEncodeRejoinAck(in RoomRejoinAck ack , Span<byte> destination , out int bytesWritten)
    {
      bytesWritten = ZeroBytes;

      if(destination.Length < RejoinAckFrameSize || !IsValidRejoinAck(in ack)) { return false; }

      destination[SenderChannelOffset] = ControlChannelSenderId;
      destination[MessageTypeOffset] = (byte)LobbyMessageType.RejoinAck;
      destination[RejoinAckAssignedPeerOffset] = ack.AssignedPeerId;
      destination[RejoinAckHostPeerOffset] = ack.HostPeerId;
      destination[RejoinAckMaxPlayerCountOffset] = ack.MaxPlayerCount;
      destination[RejoinAckPhaseOffset] = (byte)ack.Phase;
      bytesWritten = RejoinAckFrameSize;
      return true;
    }

    public static bool TryDecodeRejoinAck(ReadOnlySpan<byte> source , out RoomRejoinAck ack)
    {
      ack = default;

      if(source.Length < RejoinAckFrameSize || !TryPeekMessageType(source , out LobbyMessageType messageType) || messageType != LobbyMessageType.RejoinAck) { return false; }

      byte rawPhase = source[RejoinAckPhaseOffset];
      if(rawPhase > MaxPhaseValue) { return false; }

      RoomRejoinAck candidate = new() { AssignedPeerId = source[RejoinAckAssignedPeerOffset] , HostPeerId = source[RejoinAckHostPeerOffset] , MaxPlayerCount = source[RejoinAckMaxPlayerCountOffset] , Phase = (LobbyRoomPhase)rawPhase };

      if(!IsValidRejoinAck(in candidate)) { return false; }

      ack = candidate;
      return true;
    }

    public static bool TryEncodeSetDisplayName(string rawDisplayName , Span<byte> destination , out int bytesWritten)
    {
      bytesWritten = ZeroBytes;

      string sanitised = PlayerDisplayNameUtility.Sanitise(rawDisplayName);
      int nameByteLength = sanitised.Length > ZeroBytes ? Encoding.UTF8.GetByteCount(sanitised) : ZeroBytes;
      int totalBytes = SetDisplayNameHeaderSize + nameByteLength;

      if(nameByteLength > PlayerDisplayNameUtility.MaxDisplayNameByteLength || destination.Length < totalBytes) { return false; }

      destination[SenderChannelOffset] = ControlChannelSenderId;
      destination[MessageTypeOffset] = (byte)LobbyMessageType.SetDisplayName;
      destination[DisplayNameLengthOffset] = (byte)nameByteLength;

      if(nameByteLength > ZeroBytes) { Encoding.UTF8.GetBytes(sanitised.AsSpan() , destination.Slice(SetDisplayNameHeaderSize , nameByteLength)); }

      bytesWritten = totalBytes;
      return true;
    }

    public static bool TryDecodeSetDisplayName(ReadOnlySpan<byte> source , out string displayName)
    {
      displayName = string.Empty;

      if(source.Length < SetDisplayNameHeaderSize || !TryPeekMessageType(source , out LobbyMessageType messageType) || messageType != LobbyMessageType.SetDisplayName) { return false; }

      byte nameByteLength = source[DisplayNameLengthOffset];
      if(nameByteLength > PlayerDisplayNameUtility.MaxDisplayNameByteLength || source.Length < SetDisplayNameHeaderSize + nameByteLength) { return false; }

      if(nameByteLength == ZeroBytes) { return true; }

      displayName = PlayerDisplayNameUtility.Sanitise(Encoding.UTF8.GetString(source.Slice(SetDisplayNameHeaderSize , nameByteLength)));
      return true;
    }

    public static bool TryEncodeSeatProfiles(ReadOnlySpan<string> seatDisplayNames , Span<byte> destination , out int bytesWritten)
    {
      bytesWritten = ZeroBytes;

      if(seatDisplayNames.Length < ProximityGameState.MaxPlayerCount || destination.Length < SeatProfilesMinFrameSize) { return false; }

      destination[SenderChannelOffset] = ControlChannelSenderId;
      destination[MessageTypeOffset] = (byte)LobbyMessageType.SeatProfiles;
      int cursor = HeaderByteSize;

      for(int i = StartIndex ; i < ProximityGameState.MaxPlayerCount ; i++)
      {
        string sanitised = PlayerDisplayNameUtility.Sanitise(seatDisplayNames[i]);
        int nameByteLength = sanitised.Length > ZeroBytes ? Encoding.UTF8.GetByteCount(sanitised) : ZeroBytes;

        if(nameByteLength > PlayerDisplayNameUtility.MaxDisplayNameByteLength || cursor + DisplayNameLengthByteSize + nameByteLength > destination.Length) { return false; }

        destination[cursor++] = (byte)nameByteLength;
        if(nameByteLength > ZeroBytes)
        {
          Encoding.UTF8.GetBytes(sanitised.AsSpan() , destination.Slice(cursor , nameByteLength));
          cursor += nameByteLength;
        }
      }

      bytesWritten = cursor;
      return true;
    }

    public static bool TryDecodeSeatProfiles(ReadOnlySpan<byte> source , Span<string> seatDisplayNames)
    {
      if(seatDisplayNames.Length < ProximityGameState.MaxPlayerCount || source.Length < SeatProfilesMinFrameSize || !TryPeekMessageType(source , out LobbyMessageType messageType) || messageType != LobbyMessageType.SeatProfiles) { return false; }

      int validationCursor = HeaderByteSize;
      for(int i = StartIndex ; i < ProximityGameState.MaxPlayerCount ; i++)
      {
        if(validationCursor >= source.Length) { return false; }

        byte nameByteLength = source[validationCursor++];
        if(nameByteLength > PlayerDisplayNameUtility.MaxDisplayNameByteLength || validationCursor + nameByteLength > source.Length) { return false; }

        validationCursor += nameByteLength;
      }

      int readCursor = HeaderByteSize;
      for(int i = StartIndex ; i < ProximityGameState.MaxPlayerCount ; i++)
      {
        byte nameByteLength = source[readCursor++];
        if(nameByteLength == ZeroBytes) { seatDisplayNames[i] = string.Empty; }
        else
        {
          seatDisplayNames[i] = PlayerDisplayNameUtility.Sanitise(Encoding.UTF8.GetString(source.Slice(readCursor , nameByteLength)));
          readCursor += nameByteLength;
        }
      }

      return true;
    }

    private static bool IsValidRoster(in RoomSeatRoster roster)
    {
      bool validAssigned = roster.AssignedPeerId >= ProximityGameState.Player1Id && roster.AssignedPeerId <= ProximityGameState.MaxPlayerCount;
      bool validHost = roster.HostPeerId == UnassignedPeerId || (roster.HostPeerId >= ProximityGameState.Player1Id && roster.HostPeerId <= ProximityGameState.MaxPlayerCount);
      bool validCapacity = roster.MaxPlayerCount >= ProximityGameState.MinPlayerCount && roster.MaxPlayerCount <= ProximityGameState.MaxPlayerCount;
      bool validMasks = (roster.OccupiedSeatMask & ~MaxSeatMask) == UnassignedPeerId && (roster.ReadySeatMask & ~MaxSeatMask) == UnassignedPeerId;
      return validAssigned && validHost && validCapacity && validMasks;
    }

    private static bool IsValidHandshake(in MatchHandshakePacket packet)
    {
      bool validPlayers = packet.PlayerCount >= ProximityGameState.MinPlayerCount && packet.PlayerCount <= ProximityGameState.MaxPlayerCount;
      bool validAssigned = packet.AssignedPlayerId == UnassignedPeerId || (packet.AssignedPlayerId >= ProximityGameState.Player1Id && packet.AssignedPlayerId <= ProximityGameState.MaxPlayerCount);
      bool validHost = packet.HostPlayerId >= ProximityGameState.Player1Id && packet.HostPlayerId <= ProximityGameState.MaxPlayerCount;
      bool validBudget = packet.TileBudget > ZeroTileBudget;
      bool validFlags = ((byte)packet.RuleFlags & ~(byte)MatchRuleFlags.AllValid) == UnassignedPeerId;
      bool validHoles = MatchRulesConfig.IsValidHoleBounds(packet.MinHoleCount , packet.MaxHoleCount);
      bool validAiMask = SeatMaskUtility.IsValidAiMask(packet.AiSeatMask , packet.PlayerCount , packet.HostPlayerId , packet.AssignedPlayerId);
      return validPlayers && validAssigned && validHost && validBudget && validFlags && validHoles && validAiMask;
    }

    private static bool IsValidRejoinAck(in RoomRejoinAck ack)
    {
      bool validAssigned = ack.AssignedPeerId >= ProximityGameState.Player1Id && ack.AssignedPeerId <= ProximityGameState.MaxPlayerCount;
      bool validHost = ack.HostPeerId >= ProximityGameState.Player1Id && ack.HostPeerId <= ProximityGameState.MaxPlayerCount;
      bool validCapacity = ack.MaxPlayerCount >= ProximityGameState.MinPlayerCount && ack.MaxPlayerCount <= ProximityGameState.MaxPlayerCount;
      return validAssigned && validHost && validCapacity;
    }
  }
}