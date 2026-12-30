namespace Tests.Editor.AI
{
  using Lobby;
  using NUnit.Framework;
  using Runtime.Lobby;
  using Runtime.State;
  using Runtime.Transport;
  using System;

  [TestFixture]
  public sealed class AiSeatConfigurationTests
  {
    private const byte CellOne = 1;
    private const byte CellZero = 0;
    private const uint DigestIntervalOneTick = 1u;
    private const byte EightHoles = 8;
    private const byte FourPlayers = 4;
    private const uint MatchSeed = 54321u;
    private const byte OutOfRangeSeatMask = 0x18;
    private const string RelayBaseUrl = "wss://proximity-room-relay.workers.dev";
    private const string RoomCode = "M4T8K2";
    private const byte SixteenHoles = 16;
    private const byte ThreePlayers = 3;
    private const byte TileBudgetFourPlayers = 24;
    private const byte TileBudgetThreePlayers = 32;
    private const byte TwoPlayers = 2;
    private const long ZeroAllocatedBytes = 0L;
    private const int ZeroOffset = 0;

    [Test]
    public void SeatMaskUtility_SinglePlayerAndAutoFillMasks_BuildValidateAndSanitise_WithZeroHeapAllocations()
    {
      // Warm up JIT
      _ = SeatMaskUtility.BuildSinglePlayerAiMask(FourPlayers);
      _ = SeatMaskUtility.ComputeAutoFillAiMask(ThreePlayers , SeatMaskUtility.CreateSeatBit(ProximityGameState.Player1Id));
      _ = SeatMaskUtility.SanitiseAiMask(OutOfRangeSeatMask , ThreePlayers , ProximityGameState.Player1Id);
      _ = SeatMaskUtility.IsValidAiMask(SeatMaskUtility.EmptyMask , ThreePlayers , ProximityGameState.Player1Id);

      byte p1Bit = SeatMaskUtility.CreateSeatBit(ProximityGameState.Player1Id);
      byte p2Bit = SeatMaskUtility.CreateSeatBit(ProximityGameState.Player2Id);
      byte p3Bit = SeatMaskUtility.CreateSeatBit(ProximityGameState.Player3Id);
      byte p4Bit = SeatMaskUtility.CreateSeatBit(ProximityGameState.Player4Id);

      long allocatedBefore = GC.GetAllocatedBytesForCurrentThread();

      byte sp2 = SeatMaskUtility.BuildSinglePlayerAiMask(TwoPlayers);
      byte sp3 = SeatMaskUtility.BuildSinglePlayerAiMask(ThreePlayers);
      byte sp4 = SeatMaskUtility.BuildSinglePlayerAiMask(FourPlayers);
      byte onlineTwoOfThree = SeatMaskUtility.ComputeAutoFillAiMask(ThreePlayers , (byte)(p1Bit | p2Bit));
      byte onlineSplitFour = SeatMaskUtility.ComputeAutoFillAiMask(FourPlayers , (byte)(p1Bit | p3Bit));
      byte sanitised = SeatMaskUtility.SanitiseAiMask((byte)(p1Bit | p3Bit | OutOfRangeSeatMask) , ThreePlayers , ProximityGameState.Player1Id);
      bool hostAsAiValid = SeatMaskUtility.IsValidAiMask(p1Bit , TwoPlayers , ProximityGameState.Player1Id);
      bool assignedHumanAsAiValid = SeatMaskUtility.IsValidAiMask(p2Bit , TwoPlayers , ProximityGameState.Player1Id , ProximityGameState.Player2Id);
      bool outOfRangeValid = SeatMaskUtility.IsValidAiMask(p4Bit , ThreePlayers , ProximityGameState.Player1Id);

      long allocatedBytes = GC.GetAllocatedBytesForCurrentThread() - allocatedBefore;

      Assert.That(allocatedBytes , Is.EqualTo(ZeroAllocatedBytes));
      Assert.That(sp2 , Is.EqualTo(p2Bit));
      Assert.That(sp3 , Is.EqualTo((byte)(p2Bit | p3Bit)));
      Assert.That(sp4 , Is.EqualTo((byte)(p2Bit | p3Bit | p4Bit)));
      Assert.That(onlineTwoOfThree , Is.EqualTo(p3Bit));
      Assert.That(onlineSplitFour , Is.EqualTo((byte)(p2Bit | p4Bit)));
      Assert.That(sanitised , Is.EqualTo(p3Bit));
      Assert.That(hostAsAiValid , Is.False);
      Assert.That(assignedHumanAsAiValid , Is.False);
      Assert.That(outOfRangeValid , Is.False);
    }

    [Test]
    public void MatchHandshake_RoundTripsAiSeatMask_AcrossLobbyAndTransportCodecs_WithZeroHeapAllocations()
    {
      byte[] lobbyBuffer = new byte[LobbyPacketCodec.MaxControlFrameSize];
      byte[] transportBuffer = new byte[ProximityPacketCodec.MaxPacketSize];
      byte expectedAiMask = SeatMaskUtility.CreateSeatBit(ProximityGameState.Player3Id);
      MatchRulesConfig rules = MatchRulesConfig.Create(randomTurns : true , enableHoles : true , EightHoles , SixteenHoles);

      MatchHandshakePacket original = new()
      {
        MatchSeed = MatchSeed ,
        PlayerCount = ThreePlayers ,
        AssignedPlayerId = ProximityGameState.Player2Id ,
        TileBudget = TileBudgetThreePlayers ,
        HostPlayerId = ProximityGameState.Player1Id ,
        RuleFlags = rules.RuleFlags ,
        MinHoleCount = rules.MinHoleCount ,
        MaxHoleCount = rules.MaxHoleCount ,
        AiSeatMask = expectedAiMask
      };

      MatchHandshakePacket invalidHostAsAi = original;
      invalidHostAsAi.AiSeatMask = SeatMaskUtility.CreateSeatBit(ProximityGameState.Player1Id);

      // Warm up JIT
      LobbyPacketCodec.TryEncodeMatchHandshake(in original , lobbyBuffer , out _);
      LobbyPacketCodec.TryDecodeMatchHandshake(lobbyBuffer , out _);
      ProximityPacketCodec.TryEncodeMatchHandshake(in original , transportBuffer , out _);
      ProximityPacketCodec.TryDecodeMatchHandshake(transportBuffer , out _);

      long allocatedBefore = GC.GetAllocatedBytesForCurrentThread();

      bool lobbyEncoded = LobbyPacketCodec.TryEncodeMatchHandshake(in original , lobbyBuffer , out int lobbyBytes);
      bool lobbyDecoded = LobbyPacketCodec.TryDecodeMatchHandshake(lobbyBuffer.AsSpan(ZeroOffset , lobbyBytes) , out MatchHandshakePacket lobbyResult);
      bool invalidRejected = LobbyPacketCodec.TryEncodeMatchHandshake(in invalidHostAsAi , lobbyBuffer , out _);

      bool transportEncoded = ProximityPacketCodec.TryEncodeMatchHandshake(in original , transportBuffer , out int transportBytes);
      bool transportDecoded = ProximityPacketCodec.TryDecodeMatchHandshake(transportBuffer.AsSpan(ZeroOffset , transportBytes) , out MatchHandshakePacket transportResult);

      long allocatedBytes = GC.GetAllocatedBytesForCurrentThread() - allocatedBefore;

      Assert.That(allocatedBytes , Is.EqualTo(ZeroAllocatedBytes));
      Assert.That(lobbyEncoded && lobbyDecoded , Is.True);
      Assert.That(lobbyBytes , Is.EqualTo(LobbyPacketCodec.MatchHandshakeFrameSize));
      Assert.That(lobbyResult , Is.EqualTo(original));
      Assert.That(invalidRejected , Is.False);
      Assert.That(transportEncoded && transportDecoded , Is.True);
      Assert.That(transportResult , Is.EqualTo(original));
    }

    [TestCase(TwoPlayers)]
    [TestCase(ThreePlayers)]
    [TestCase(FourPlayers)]
    public void StartSinglePlayerMatch_AssignsAiSeatsAndBlocksHumanInputOnAiTurns(byte playerCount)
    {
      ProximityPeerSession session = new(new());
      session.StartSinglePlayerMatch(MatchSeed , playerCount);

      Assert.That(session.IsAiSeat(ProximityGameState.Player1Id) , Is.False);
      Assert.That(session.IsActivePlayerAi , Is.False);

      for(byte seat = ProximityGameState.Player2Id ; seat <= playerCount ; seat++) { Assert.That(session.IsAiSeat(seat) , Is.True); }

      // Human P1 plays tick 0 -> advances turn to AI P2
      Assert.That(session.TrySubmitLocalMove(CellZero , out _) , Is.True);
      Assert.That(session.CurrentState.ActivePlayerId , Is.EqualTo(ProximityGameState.Player2Id));
      Assert.That(session.IsActivePlayerAi , Is.True);

      // Human board click must not hijack an AI seat's turn
      Assert.That(session.TrySubmitLocalMove(CellOne , out _) , Is.False);
    }

    [Test]
    public void OnlineLobbyAndSession_TwoHumansInThreePlayerRoom_AutoFillsThirdSeatWithAiAndBlocksAiSeatRejoin_WithZeroHeapAllocations()
    {
      WarmUpMixedOnlineHotPaths();

      InMemoryRoomRelayHub hub = new();
      using FakeRoomWebSocketClient ws1 = hub.CreateClient();
      using FakeRoomWebSocketClient ws2 = hub.CreateClient();

      RoomLobbyClient l1 = new(ws1);
      RoomLobbyClient l2 = new(ws2);

      Assert.That(l1.TryConnectAndJoin(RelayBaseUrl , RoomCode.AsSpan() , ThreePlayers) , Is.True);
      Assert.That(l2.TryConnectAndJoin(RelayBaseUrl , RoomCode.AsSpan() , ThreePlayers) , Is.True);

      byte expectedAiSeatMask = SeatMaskUtility.CreateSeatBit(ProximityGameState.Player3Id);
      MatchRulesConfig rules = MatchRulesConfig.Create(randomTurns : false , enableHoles : true , EightHoles , EightHoles);

      l1.Poll();
      l2.Poll();
      l1.Poll();
      l2.Poll();

      l1.TrySetReady(true);
      l2.TrySetReady(true);
      l1.Poll();
      l2.Poll();

      Assert.That(l1.TryDispatchMatchHandshake(MatchSeed , TileBudgetThreePlayers , requireAllReady : true , out MatchHandshakePacket requested , rules , fillEmptySeatsWithAi : true) , Is.True);
      l1.Poll();
      l2.Poll();

      Assert.That(l1.HasReceivedMatchHandshake && l2.HasReceivedMatchHandshake , Is.True);
      Assert.That(requested.AiSeatMask , Is.EqualTo(expectedAiSeatMask));
      Assert.That(l1.ReceivedMatchHandshake.PlayerCount , Is.EqualTo(ThreePlayers));
      Assert.That(l1.ReceivedMatchHandshake.AiSeatMask , Is.EqualTo(expectedAiSeatMask));
      Assert.That(l2.ReceivedMatchHandshake.AiSeatMask , Is.EqualTo(expectedAiSeatMask));

      Assert.That(l1.TryCreateMatchTransport(out WebSocketNetworkTransport t1) , Is.True);
      Assert.That(l2.TryCreateMatchTransport(out WebSocketNetworkTransport t2) , Is.True);

      MatchHandshakePacket hs = l1.ReceivedMatchHandshake;
      ProximityPeerSession p1 = new(new() , t1 , hs.HostPlayerId , DigestIntervalOneTick);
      ProximityPeerSession p2 = new(new() , t2 , hs.HostPlayerId , DigestIntervalOneTick);

      long allocatedBefore = GC.GetAllocatedBytesForCurrentThread();

      bool hostStarted = p1.StartHostMatch(hs.MatchSeed , hs.PlayerCount , hs.TileBudget , rules , hs.AiSeatMask);
      p2.Poll();

      long allocatedBytes = GC.GetAllocatedBytesForCurrentThread() - allocatedBefore;

      Assert.That(allocatedBytes , Is.EqualTo(ZeroAllocatedBytes));
      Assert.That(hostStarted , Is.True);
      Assert.That(p1.AiSeatMask , Is.EqualTo(expectedAiSeatMask));
      Assert.That(p2.AiSeatMask , Is.EqualTo(expectedAiSeatMask));
      Assert.That(p1.IsAiSeat(ProximityGameState.Player3Id) && p2.IsAiSeat(ProximityGameState.Player3Id) , Is.True);
      Assert.That(p1.IsAiSeat(ProximityGameState.Player1Id) || p2.IsAiSeat(ProximityGameState.Player2Id) , Is.False);
      Assert.That(p2.CurrentStateHash , Is.EqualTo(p1.CurrentStateHash));

      // Verify a late socket cannot reclaim AI-owned Seat 3
      using FakeRoomWebSocketClient wsIntruder = hub.CreateClient();
      Assert.That(RoomInviteUriUtility.TryBuildRelayWebSocketUri(RelayBaseUrl , RoomCode.AsSpan() , out string wsUri) , Is.True);
      Assert.That(wsIntruder.TryConnect(wsUri) , Is.True);

      byte[] rejoinBuf = new byte[LobbyPacketCodec.MaxControlFrameSize];
      Assert.That(LobbyPacketCodec.TryEncodeRejoinSeat(ProximityGameState.Player3Id , PacketHeader.CurrentProtocolVersion , rejoinBuf , out int rejoinLen) , Is.True);
      Assert.That(wsIntruder.TrySendBinary(rejoinBuf.AsSpan(ZeroOffset , rejoinLen)) , Is.True);
      Assert.That(wsIntruder.TryReceiveBinary(rejoinBuf , out int errLen) , Is.True);
      Assert.That(LobbyPacketCodec.TryDecodeRoomError(rejoinBuf.AsSpan(ZeroOffset , errLen) , out LobbyErrorCode rejoinError) , Is.True);
      Assert.That(rejoinError , Is.EqualTo(LobbyErrorCode.SeatUnavailable));
    }

    [Test]
    public void OnlineLobby_SingleHumanWithAiFill_AutoFillsRemainingThreeSeatsInFourPlayerRoom()
    {
      InMemoryRoomRelayHub hub = new();
      using FakeRoomWebSocketClient ws1 = hub.CreateClient();
      RoomLobbyClient l1 = new(ws1);

      Assert.That(l1.TryConnectAndJoin(RelayBaseUrl , RoomCode.AsSpan() , FourPlayers) , Is.True);
      l1.Poll();
      l1.Poll();

      // Without AI fill, solo host is still blocked as InsufficientPlayers
      Assert.That(l1.TryDispatchMatchHandshake(MatchSeed , TileBudgetFourPlayers , requireAllReady : false , out _ , fillEmptySeatsWithAi : false) , Is.False);
      Assert.That(l1.LastError , Is.EqualTo(LobbyErrorCode.InsufficientPlayers));

      // With AI fill, remaining seats 2, 3, 4 auto-fill as AI
      Assert.That(l1.TryDispatchMatchHandshake(MatchSeed , TileBudgetFourPlayers , requireAllReady : false , out MatchHandshakePacket requested , fillEmptySeatsWithAi : true) , Is.True);
      l1.Poll();

      byte expectedAiMask = SeatMaskUtility.BuildSinglePlayerAiMask(FourPlayers);
      Assert.That(requested.AiSeatMask , Is.EqualTo(expectedAiMask));
      Assert.That(l1.HasReceivedMatchHandshake , Is.True);
      Assert.That(l1.ReceivedMatchHandshake.PlayerCount , Is.EqualTo(FourPlayers));
      Assert.That(l1.ReceivedMatchHandshake.AiSeatMask , Is.EqualTo(expectedAiMask));
    }

    private static void WarmUpMixedOnlineHotPaths()
    {
      InMemoryRoomRelayHub hub = new();
      using FakeRoomWebSocketClient ws1 = hub.CreateClient();
      using FakeRoomWebSocketClient ws2 = hub.CreateClient();

      RoomLobbyClient l1 = new(ws1);
      RoomLobbyClient l2 = new(ws2);

      l1.TryConnectAndJoin(RelayBaseUrl , RoomCode.AsSpan() , ThreePlayers);
      l2.TryConnectAndJoin(RelayBaseUrl , RoomCode.AsSpan() , ThreePlayers);
      l1.Poll();
      l2.Poll();
      l1.Poll();
      l2.Poll();

      l1.TryDispatchMatchHandshake(MatchSeed , TileBudgetThreePlayers , requireAllReady : false , out _ , fillEmptySeatsWithAi : true);
      l1.Poll();
      l2.Poll();

      l1.TryCreateMatchTransport(out WebSocketNetworkTransport t1);
      l2.TryCreateMatchTransport(out WebSocketNetworkTransport t2);
      MatchHandshakePacket hs = l1.ReceivedMatchHandshake;
      ProximityPeerSession p1 = new(new() , t1 , hs.HostPlayerId , DigestIntervalOneTick);
      ProximityPeerSession p2 = new(new() , t2 , hs.HostPlayerId , DigestIntervalOneTick);
      p1.StartHostMatch(hs.MatchSeed , hs.PlayerCount , hs.TileBudget , default , hs.AiSeatMask);
      p2.Poll();
    }
  }
}