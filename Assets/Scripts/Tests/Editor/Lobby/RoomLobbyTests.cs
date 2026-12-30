namespace Tests.Editor.Lobby
{
  using NUnit.Framework;
  using Runtime.Lobby;
  using Runtime.State;
  using Runtime.Transport;
  using System;

  [TestFixture]
  public sealed class RoomLobbyTests
  {
    private const byte CellOne = 1;
    private const byte CellThree = 3;
    private const byte CellTwo = 2;
    private const byte CellZero = 0;
    private const uint CodeSeed = 424242u;
    private const uint DigestIntervalOneTick = 1u;
    private const string ExpectedInviteUrl = "https://proximity.pages.dev?room=K7M9P2";
    private const string ExpectedRelayWebSocketUri = "wss://proximity-room-relay.workers.dev/room/K7M9P2";
    private const uint ExpectedTickFour = 4u;
    private const string InvalidAmbiguousCode = "AB0I1O";
    private const byte InvalidProtocolVersion = 99;
    private const string InvalidRelayUrl = "https://relay.proximity.workers.dev";
    private const string IosWebAppBaseUrl = "https://proximity.pages.dev";
    private const string IosWebInviteWithExtras = "https://proximity.pages.dev/?utm=share&ROOM=k7m-9p2#lobby";
    private const uint MatchSeed = 9001u;
    private const string MixedCaseHyphenCode = " k7m-9p2 ";
    private const string NormalisedExpectedCode = "K7M9P2";
    private const string RelayBaseUrl = "wss://proximity-room-relay.workers.dev";
    private const byte TileBudgetFourPlayers = 24;
    private const byte TileBudgetTwoPlayers = 48;
    private const long ZeroAllocatedBytes = 0L;
    private const int ZeroOffset = 0;

    [Test]
    public void RoomCodeUtility_GenerateNormaliseAndValidate_EnforcesSixCharUnambiguousAlphabet_WithZeroHeapAllocations()
    {
      Span<char> warmA = stackalloc char[RoomCodeUtility.RoomCodeLength];
      Span<char> warmB = stackalloc char[RoomCodeUtility.RoomCodeLength];
      RoomCodeUtility.TryGenerateCode(CodeSeed , warmA);
      RoomCodeUtility.TryNormalise(MixedCaseHyphenCode.AsSpan() , warmB);
      RoomCodeUtility.IsValid(warmB);

      Span<char> generated = stackalloc char[RoomCodeUtility.RoomCodeLength];
      Span<char> normalised = stackalloc char[RoomCodeUtility.RoomCodeLength];
      Span<char> rejected = stackalloc char[RoomCodeUtility.RoomCodeLength];

      long allocatedBefore = GC.GetAllocatedBytesForCurrentThread();

      bool generatedOk = RoomCodeUtility.TryGenerateCode(CodeSeed , generated);
      bool generatedValid = RoomCodeUtility.IsValid(generated);
      bool normalisedOk = RoomCodeUtility.TryNormalise(MixedCaseHyphenCode.AsSpan() , normalised);
      bool ambiguousRejected = RoomCodeUtility.TryNormalise(InvalidAmbiguousCode.AsSpan() , rejected);

      long allocatedBytes = GC.GetAllocatedBytesForCurrentThread() - allocatedBefore;

      Assert.That(allocatedBytes , Is.EqualTo(ZeroAllocatedBytes));
      Assert.That(generatedOk , Is.True);
      Assert.That(generatedValid , Is.True);
      Assert.That(normalisedOk , Is.True);
      Assert.That(ambiguousRejected , Is.False);
      Assert.That(normalised.SequenceEqual(NormalisedExpectedCode.AsSpan()) , Is.True);
    }

    [Test]
    public void RoomInviteUriUtility_BuildAndParseInviteAndRelayUris_HandlesIosWebQueryStrings_WithZeroHeapAllocations()
    {
      Span<char> warmBuffer = stackalloc char[RoomCodeUtility.RoomCodeLength];
      RoomInviteUriUtility.TryExtractRoomCodeFromUrl(IosWebInviteWithExtras.AsSpan() , warmBuffer);

      Assert.That(RoomInviteUriUtility.TryBuildInviteUrl(IosWebAppBaseUrl , MixedCaseHyphenCode.AsSpan() , out string inviteUrl) , Is.True);
      Assert.That(inviteUrl , Is.EqualTo(ExpectedInviteUrl));

      Assert.That(RoomInviteUriUtility.TryBuildRelayWebSocketUri(RelayBaseUrl , MixedCaseHyphenCode.AsSpan() , out string wsUri) , Is.True);
      Assert.That(wsUri , Is.EqualTo(ExpectedRelayWebSocketUri));

      Assert.That(RoomInviteUriUtility.TryBuildRelayWebSocketUri(InvalidRelayUrl , NormalisedExpectedCode.AsSpan() , out _) , Is.False);

      Span<char> extracted = stackalloc char[RoomCodeUtility.RoomCodeLength];

      long allocatedBefore = GC.GetAllocatedBytesForCurrentThread();
      bool extractedOk = RoomInviteUriUtility.TryExtractRoomCodeFromUrl(IosWebInviteWithExtras.AsSpan() , extracted);
      long allocatedBytes = GC.GetAllocatedBytesForCurrentThread() - allocatedBefore;

      Assert.That(allocatedBytes , Is.EqualTo(ZeroAllocatedBytes));
      Assert.That(extractedOk , Is.True);
      Assert.That(extracted.SequenceEqual(NormalisedExpectedCode.AsSpan()) , Is.True);
    }

    [Test]
    public void LobbyPacketCodec_RoundTripsAllControlFrames_WithZeroHeapAllocations()
    {
      byte[] buffer = new byte[LobbyPacketCodec.MaxControlFrameSize];

      RoomSeatRoster expectedRoster = new() { AssignedPeerId = ProximityGameState.Player2Id , HostPeerId = ProximityGameState.Player1Id , MaxPlayerCount = ProximityGameState.MaxPlayerCount , OccupiedSeatMask = (byte)(RoomSeatRoster.CreateSeatBit(ProximityGameState.Player1Id) | RoomSeatRoster.CreateSeatBit(ProximityGameState.Player2Id)) , ReadySeatMask = RoomSeatRoster.CreateSeatBit(ProximityGameState.Player1Id) , Phase = LobbyRoomPhase.WaitingForPlayers };

      MatchHandshakePacket expectedHandshake = new() { MatchSeed = MatchSeed , PlayerCount = ProximityGameState.MaxPlayerCount , AssignedPlayerId = ProximityGameState.Player3Id , TileBudget = TileBudgetFourPlayers , HostPlayerId = ProximityGameState.Player1Id };

      // Warm up JIT
      LobbyPacketCodec.TryEncodeJoinRoom(ProximityGameState.MaxPlayerCount , PacketHeader.CurrentProtocolVersion , buffer , out _);
      LobbyPacketCodec.TryDecodeJoinRoom(buffer , out _ , out _);
      LobbyPacketCodec.TryEncodeSeatRoster(in expectedRoster , buffer , out _);
      LobbyPacketCodec.TryDecodeSeatRoster(buffer , out _);
      LobbyPacketCodec.TryEncodeSetReady(true , buffer , out _);
      LobbyPacketCodec.TryDecodeSetReady(buffer , out _);
      LobbyPacketCodec.TryEncodeMatchHandshake(in expectedHandshake , buffer , out _);
      LobbyPacketCodec.TryDecodeMatchHandshake(buffer , out _);
      LobbyPacketCodec.TryEncodeRoomError(LobbyErrorCode.RoomFull , buffer , out _);
      LobbyPacketCodec.TryDecodeRoomError(buffer , out _);

      long allocatedBefore = GC.GetAllocatedBytesForCurrentThread();

      bool encJoin = LobbyPacketCodec.TryEncodeJoinRoom(ProximityGameState.MaxPlayerCount , PacketHeader.CurrentProtocolVersion , buffer , out int joinBytes);
      bool decJoin = LobbyPacketCodec.TryDecodeJoinRoom(buffer.AsSpan(ZeroOffset , joinBytes) , out byte decodedPlayers , out byte decodedProtocol);

      bool encRoster = LobbyPacketCodec.TryEncodeSeatRoster(in expectedRoster , buffer , out int rosterBytes);
      bool decRoster = LobbyPacketCodec.TryDecodeSeatRoster(buffer.AsSpan(ZeroOffset , rosterBytes) , out RoomSeatRoster decodedRoster);

      bool encReady = LobbyPacketCodec.TryEncodeSetReady(true , buffer , out int readyBytes);
      bool decReady = LobbyPacketCodec.TryDecodeSetReady(buffer.AsSpan(ZeroOffset , readyBytes) , out bool decodedReady);

      bool encHandshake = LobbyPacketCodec.TryEncodeMatchHandshake(in expectedHandshake , buffer , out int handshakeBytes);
      bool decHandshake = LobbyPacketCodec.TryDecodeMatchHandshake(buffer.AsSpan(ZeroOffset , handshakeBytes) , out MatchHandshakePacket decodedHandshake);

      bool encErr = LobbyPacketCodec.TryEncodeRoomError(LobbyErrorCode.RoomFull , buffer , out int errBytes);
      bool decErr = LobbyPacketCodec.TryDecodeRoomError(buffer.AsSpan(ZeroOffset , errBytes) , out LobbyErrorCode decodedErr);

      long allocatedBytes = GC.GetAllocatedBytesForCurrentThread() - allocatedBefore;

      Assert.That(allocatedBytes , Is.EqualTo(ZeroAllocatedBytes));
      Assert.That(encJoin && decJoin , Is.True);
      Assert.That(decodedPlayers , Is.EqualTo(ProximityGameState.MaxPlayerCount));
      Assert.That(decodedProtocol , Is.EqualTo(PacketHeader.CurrentProtocolVersion));
      Assert.That(encRoster && decRoster , Is.True);
      Assert.That(decodedRoster , Is.EqualTo(expectedRoster));
      Assert.That(encReady && decReady && decodedReady , Is.True);
      Assert.That(encHandshake && decHandshake , Is.True);
      Assert.That(decodedHandshake , Is.EqualTo(expectedHandshake));
      Assert.That(encErr && decErr , Is.True);
      Assert.That(decodedErr , Is.EqualTo(LobbyErrorCode.RoomFull));
    }

    [Test]
    public void RoomLobbyClient_FourPlayerJoinReadyAndHandshake_AssignsDeterministicSeats_WithZeroHeapAllocations()
    {
      WarmUpLobbyHotPaths();

      InMemoryRoomRelayHub hub = new();
      using FakeRoomWebSocketClient ws1 = hub.CreateClient();
      using FakeRoomWebSocketClient ws2 = hub.CreateClient();
      using FakeRoomWebSocketClient ws3 = hub.CreateClient();
      using FakeRoomWebSocketClient ws4 = hub.CreateClient();

      RoomLobbyClient l1 = new(ws1);
      RoomLobbyClient l2 = new(ws2);
      RoomLobbyClient l3 = new(ws3);
      RoomLobbyClient l4 = new(ws4);

      Assert.That(l1.TryConnectAndJoin(RelayBaseUrl , NormalisedExpectedCode.AsSpan() , ProximityGameState.MaxPlayerCount) , Is.True);
      Assert.That(l2.TryConnectAndJoin(RelayBaseUrl , NormalisedExpectedCode.AsSpan() , ProximityGameState.MaxPlayerCount) , Is.True);
      Assert.That(l3.TryConnectAndJoin(RelayBaseUrl , NormalisedExpectedCode.AsSpan() , ProximityGameState.MaxPlayerCount) , Is.True);
      Assert.That(l4.TryConnectAndJoin(RelayBaseUrl , NormalisedExpectedCode.AsSpan() , ProximityGameState.MaxPlayerCount) , Is.True);

      long allocatedBefore = GC.GetAllocatedBytesForCurrentThread();

      PollAll(l1 , l2 , l3 , l4);
      PollAll(l1 , l2 , l3 , l4);

      bool ready1 = l1.TrySetReady(true);
      bool ready2 = l2.TrySetReady(true);
      bool ready3 = l3.TrySetReady(true);
      bool ready4 = l4.TrySetReady(true);
      PollAll(l1 , l2 , l3 , l4);

      bool dispatched = l1.TryDispatchMatchHandshake(MatchSeed , TileBudgetFourPlayers , requireAllReady : true , out _);
      PollAll(l1 , l2 , l3 , l4);

      long allocatedBytes = GC.GetAllocatedBytesForCurrentThread() - allocatedBefore;

      Assert.That(allocatedBytes , Is.EqualTo(ZeroAllocatedBytes));
      Assert.That(ready1 && ready2 && ready3 && ready4 , Is.True);
      Assert.That(dispatched , Is.True);

      Assert.That(l1.LocalSeatId , Is.EqualTo(ProximityGameState.Player1Id));
      Assert.That(l2.LocalSeatId , Is.EqualTo(ProximityGameState.Player2Id));
      Assert.That(l3.LocalSeatId , Is.EqualTo(ProximityGameState.Player3Id));
      Assert.That(l4.LocalSeatId , Is.EqualTo(ProximityGameState.Player4Id));

      Assert.That(l1.IsHost , Is.True);
      Assert.That(l2.IsHost , Is.False);
      Assert.That(l1.HasReceivedMatchHandshake && l2.HasReceivedMatchHandshake && l3.HasReceivedMatchHandshake && l4.HasReceivedMatchHandshake , Is.True);

      Assert.That(l1.ReceivedMatchHandshake.AssignedPlayerId , Is.EqualTo(ProximityGameState.Player1Id));
      Assert.That(l2.ReceivedMatchHandshake.AssignedPlayerId , Is.EqualTo(ProximityGameState.Player2Id));
      Assert.That(l3.ReceivedMatchHandshake.AssignedPlayerId , Is.EqualTo(ProximityGameState.Player3Id));
      Assert.That(l4.ReceivedMatchHandshake.AssignedPlayerId , Is.EqualTo(ProximityGameState.Player4Id));
      Assert.That(l4.ReceivedMatchHandshake.MatchSeed , Is.EqualTo(MatchSeed));
      Assert.That(l4.ReceivedMatchHandshake.PlayerCount , Is.EqualTo(ProximityGameState.MaxPlayerCount));
      Assert.That(l4.ReceivedMatchHandshake.TileBudget , Is.EqualTo(TileBudgetFourPlayers));
      Assert.That(l4.ReceivedMatchHandshake.HostPlayerId , Is.EqualTo(ProximityGameState.Player1Id));
    }

    [Test]
    public void RoomLobbyClient_EnforcesRoomCapacityHostAuthorityProtocolAndLateJoinGuards()
    {
      InMemoryRoomRelayHub hub = new();
      using FakeRoomWebSocketClient ws1 = hub.CreateClient();
      using FakeRoomWebSocketClient ws2 = hub.CreateClient();
      using FakeRoomWebSocketClient ws3 = hub.CreateClient();
      using FakeRoomWebSocketClient wsBadProtocol = hub.CreateClient();

      RoomLobbyClient l1 = new(ws1);
      RoomLobbyClient l2 = new(ws2);
      RoomLobbyClient l3 = new(ws3);

      // 2-player room
      l1.TryConnectAndJoin(RelayBaseUrl , NormalisedExpectedCode.AsSpan() , ProximityGameState.MinPlayerCount);
      l1.Poll();

      // Host cannot start with only 1 player
      Assert.That(l1.TryDispatchMatchHandshake(MatchSeed , TileBudgetTwoPlayers , requireAllReady : false , out _) , Is.False);
      Assert.That(l1.LastError , Is.EqualTo(LobbyErrorCode.InsufficientPlayers));

      // Second player joins
      l2.TryConnectAndJoin(RelayBaseUrl , NormalisedExpectedCode.AsSpan() , ProximityGameState.MinPlayerCount);
      l2.Poll();
      l1.Poll();

      // Non-host cannot dispatch handshake
      Assert.That(l2.TryDispatchMatchHandshake(MatchSeed , TileBudgetTwoPlayers , requireAllReady : false , out _) , Is.False);
      Assert.That(l2.LastError , Is.EqualTo(LobbyErrorCode.NotHost));

      // Host blocked when requireAllReady is true and players are not ready
      Assert.That(l1.TryDispatchMatchHandshake(MatchSeed , TileBudgetTwoPlayers , requireAllReady : true , out _) , Is.False);
      Assert.That(l1.LastError , Is.EqualTo(LobbyErrorCode.PlayersNotReady));

      // Third player rejected as RoomFull
      l3.TryConnectAndJoin(RelayBaseUrl , NormalisedExpectedCode.AsSpan() , ProximityGameState.MinPlayerCount);
      l3.Poll();
      l3.Poll();
      Assert.That(l3.HasJoinedRoom , Is.False);
      Assert.That(l3.LastError , Is.EqualTo(LobbyErrorCode.RoomFull));

      // Bad protocol rejected with ProtocolMismatch
      Assert.That(RoomInviteUriUtility.TryBuildRelayWebSocketUri(RelayBaseUrl , NormalisedExpectedCode.AsSpan() , out string wsUri) , Is.True);
      Assert.That(wsBadProtocol.TryConnect(wsUri) , Is.True);
      byte[] badJoin = new byte[LobbyPacketCodec.JoinRoomFrameSize];
      Assert.That(LobbyPacketCodec.TryEncodeJoinRoom(ProximityGameState.MinPlayerCount , InvalidProtocolVersion , badJoin , out _) , Is.True);
      Assert.That(wsBadProtocol.TrySendBinary(badJoin) , Is.True);
      byte[] errRx = new byte[LobbyPacketCodec.MaxControlFrameSize];
      Assert.That(wsBadProtocol.TryReceiveBinary(errRx , out int errLen) , Is.True);
      Assert.That(LobbyPacketCodec.TryDecodeRoomError(errRx.AsSpan(ZeroOffset , errLen) , out LobbyErrorCode protocolErr) , Is.True);
      Assert.That(protocolErr , Is.EqualTo(LobbyErrorCode.ProtocolMismatch));

      // Start match, then verify late joiner gets MatchAlreadyStarted
      Assert.That(l1.TryDispatchMatchHandshake(MatchSeed , TileBudgetTwoPlayers , requireAllReady : false , out _) , Is.True);
      l1.Poll();
      l2.Poll();

      using FakeRoomWebSocketClient wsLate = hub.CreateClient();
      RoomLobbyClient lateClient = new(wsLate);
      lateClient.TryConnectAndJoin(RelayBaseUrl , NormalisedExpectedCode.AsSpan() , ProximityGameState.MinPlayerCount);
      lateClient.Poll();
      lateClient.Poll();
      Assert.That(lateClient.LastError , Is.EqualTo(LobbyErrorCode.MatchAlreadyStarted));
    }

    [Test]
    public void RoomLobbyClient_HostDisconnectBeforeMatch_MigratesHostAndReassignsLowestSeat()
    {
      InMemoryRoomRelayHub hub = new();
      using FakeRoomWebSocketClient ws1 = hub.CreateClient();
      using FakeRoomWebSocketClient ws2 = hub.CreateClient();
      using FakeRoomWebSocketClient ws3 = hub.CreateClient();

      RoomLobbyClient l1 = new(ws1);
      RoomLobbyClient l2 = new(ws2);
      RoomLobbyClient l3 = new(ws3);

      l1.TryConnectAndJoin(RelayBaseUrl , NormalisedExpectedCode.AsSpan() , ProximityGameState.MaxPlayerCount);
      l1.Poll();
      l2.TryConnectAndJoin(RelayBaseUrl , NormalisedExpectedCode.AsSpan() , ProximityGameState.MaxPlayerCount);
      l2.Poll();
      l1.Poll();

      Assert.That(l1.IsHost , Is.True);
      Assert.That(l2.LocalSeatId , Is.EqualTo(ProximityGameState.Player2Id));

      // Host leaves before match starts -> Player 2 becomes host
      l1.LeaveRoom();
      l2.Poll();
      Assert.That(l2.IsHost , Is.True);
      Assert.That(l2.Roster.HostPeerId , Is.EqualTo(ProximityGameState.Player2Id));

      // New joiner deterministically fills freed Seat 1 while Player 2 remains host
      l3.TryConnectAndJoin(RelayBaseUrl , NormalisedExpectedCode.AsSpan() , ProximityGameState.MaxPlayerCount);
      l3.Poll();
      l2.Poll();

      Assert.That(l3.LocalSeatId , Is.EqualTo(ProximityGameState.Player1Id));
      Assert.That(l3.IsHost , Is.False);
      Assert.That(l2.IsHost , Is.True);
    }

    [Test]
    public void RoomLobbyClient_HandOffToWebSocketTransportAndProximityPeerSession_ConvergesFourPeersWithZeroHeapAllocations()
    {
      WarmUpLobbyHotPaths();

      InMemoryRoomRelayHub hub = new();
      using FakeRoomWebSocketClient ws1 = hub.CreateClient();
      using FakeRoomWebSocketClient ws2 = hub.CreateClient();
      using FakeRoomWebSocketClient ws3 = hub.CreateClient();
      using FakeRoomWebSocketClient ws4 = hub.CreateClient();

      RoomLobbyClient l1 = new(ws1);
      RoomLobbyClient l2 = new(ws2);
      RoomLobbyClient l3 = new(ws3);
      RoomLobbyClient l4 = new(ws4);

      l1.TryConnectAndJoin(RelayBaseUrl , NormalisedExpectedCode.AsSpan() , ProximityGameState.MaxPlayerCount);
      l2.TryConnectAndJoin(RelayBaseUrl , NormalisedExpectedCode.AsSpan() , ProximityGameState.MaxPlayerCount);
      l3.TryConnectAndJoin(RelayBaseUrl , NormalisedExpectedCode.AsSpan() , ProximityGameState.MaxPlayerCount);
      l4.TryConnectAndJoin(RelayBaseUrl , NormalisedExpectedCode.AsSpan() , ProximityGameState.MaxPlayerCount);
      PollAll(l1 , l2 , l3 , l4);
      PollAll(l1 , l2 , l3 , l4);

      l1.TrySetReady(true);
      l2.TrySetReady(true);
      l3.TrySetReady(true);
      l4.TrySetReady(true);
      PollAll(l1 , l2 , l3 , l4);

      Assert.That(l1.TryDispatchMatchHandshake(MatchSeed , TileBudgetFourPlayers , requireAllReady : true , out _) , Is.True);
      PollAll(l1 , l2 , l3 , l4);

      Assert.That(l1.TryCreateMatchTransport(out WebSocketNetworkTransport t1) , Is.True);
      Assert.That(l2.TryCreateMatchTransport(out WebSocketNetworkTransport t2) , Is.True);
      Assert.That(l3.TryCreateMatchTransport(out WebSocketNetworkTransport t3) , Is.True);
      Assert.That(l4.TryCreateMatchTransport(out WebSocketNetworkTransport t4) , Is.True);

      MatchHandshakePacket hs = l1.ReceivedMatchHandshake;
      ProximityPeerSession p1 = new(new() , t1 , hs.HostPlayerId , DigestIntervalOneTick);
      ProximityPeerSession p2 = new(new() , t2 , hs.HostPlayerId , DigestIntervalOneTick);
      ProximityPeerSession p3 = new(new() , t3 , hs.HostPlayerId , DigestIntervalOneTick);
      ProximityPeerSession p4 = new(new() , t4 , hs.HostPlayerId , DigestIntervalOneTick);

      long allocatedBefore = GC.GetAllocatedBytesForCurrentThread();

      p1.StartHostMatch(hs.MatchSeed , hs.PlayerCount);
      PollAllSessions(p1 , p2 , p3 , p4);

      p1.TrySubmitLocalMove(CellZero , out _);
      PollAllSessions(p1 , p2 , p3 , p4);

      p2.TrySubmitLocalMove(CellOne , out _);
      PollAllSessions(p1 , p2 , p3 , p4);

      p3.TrySubmitLocalMove(CellTwo , out _);
      PollAllSessions(p1 , p2 , p3 , p4);

      p4.TrySubmitLocalMove(CellThree , out _);
      PollAllSessions(p1 , p2 , p3 , p4);
      PollAllSessions(p1 , p2 , p3 , p4);

      ulong expectedHash = p1.CurrentStateHash;
      long allocatedBytes = GC.GetAllocatedBytesForCurrentThread() - allocatedBefore;

      Assert.That(allocatedBytes , Is.EqualTo(ZeroAllocatedBytes));
      Assert.That(p1.CurrentState.SimulationTick , Is.EqualTo(ExpectedTickFour));
      Assert.That(p2.CurrentStateHash , Is.EqualTo(expectedHash));
      Assert.That(p3.CurrentStateHash , Is.EqualTo(expectedHash));
      Assert.That(p4.CurrentStateHash , Is.EqualTo(expectedHash));
    }

    private static void PollAll(RoomLobbyClient l1 , RoomLobbyClient l2 , RoomLobbyClient l3 , RoomLobbyClient l4)
    {
      l1.Poll();
      l2.Poll();
      l3.Poll();
      l4.Poll();
    }

    private static void PollAllSessions(ProximityPeerSession p1 , ProximityPeerSession p2 , ProximityPeerSession p3 , ProximityPeerSession p4)
    {
      p1.Poll();
      p2.Poll();
      p3.Poll();
      p4.Poll();
    }

    private static void WarmUpLobbyHotPaths()
    {
      InMemoryRoomRelayHub hub = new();
      using FakeRoomWebSocketClient ws1 = hub.CreateClient();
      using FakeRoomWebSocketClient ws2 = hub.CreateClient();

      RoomLobbyClient l1 = new(ws1);
      RoomLobbyClient l2 = new(ws2);

      l1.TryConnectAndJoin(RelayBaseUrl , NormalisedExpectedCode.AsSpan() , ProximityGameState.MinPlayerCount);
      l2.TryConnectAndJoin(RelayBaseUrl , NormalisedExpectedCode.AsSpan() , ProximityGameState.MinPlayerCount);
      l1.Poll();
      l2.Poll();
      l1.Poll();
      l2.Poll();
      l1.TrySetReady(true);
      l2.TrySetReady(true);
      l1.Poll();
      l2.Poll();
      l1.TryDispatchMatchHandshake(MatchSeed , TileBudgetTwoPlayers , requireAllReady : true , out _);
      l1.Poll();
      l2.Poll();

      l1.TryCreateMatchTransport(out WebSocketNetworkTransport t1);
      l2.TryCreateMatchTransport(out WebSocketNetworkTransport t2);
      MatchHandshakePacket hs = l1.ReceivedMatchHandshake;
      ProximityPeerSession p1 = new(new() , t1 , hs.HostPlayerId , DigestIntervalOneTick);
      ProximityPeerSession p2 = new(new() , t2 , hs.HostPlayerId , DigestIntervalOneTick);
      p1.StartHostMatch(hs.MatchSeed , hs.PlayerCount);
      p2.Poll();
      p1.TrySubmitLocalMove(CellZero , out _);
      p2.Poll();
      p1.Poll();
    }
  }
}