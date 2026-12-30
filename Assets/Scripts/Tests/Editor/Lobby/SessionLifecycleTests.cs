namespace Tests.Editor.Lobby
{
  using NUnit.Framework;
  using Runtime.Lobby;
  using Runtime.State;
  using Runtime.Transport;
  using System;

  [TestFixture]
  public sealed class SessionLifecycleTests
  {
    private const int AttemptFive = 5;
    private const int AttemptOne = 1;
    private const int AttemptTwo = 2;
    private const int AttemptZero = 0;
    private const byte CellFive = 5;
    private const byte CellFour = 4;
    private const byte CellOne = 1;
    private const byte CellThree = 3;
    private const byte CellTwo = 2;
    private const byte CellZero = 0;
    private const uint DigestIntervalOneTick = 1u;
    private const float ExpectedBackoffFourSeconds = 4.0f;
    private const float ExpectedBackoffHalfSecond = 0.5f;
    private const float ExpectedBackoffOneSecond = 1.0f;
    private const float ExpectedBackoffTwoSeconds = 2.0f;
    private const uint ExpectedOneCount = 1u;
    private const uint ExpectedTickFour = 4u;
    private const uint ExpectedTickSix = 6u;
    private const uint ExpectedTwoCount = 2u;
    private const uint ExpectedZeroCount = 0u;
    private const float FrameDeltaSeconds = 0.016f;
    private const byte InvalidSeatId = 9;
    private const uint MatchSeed = 7711u;
    private const int MaxRetriesThree = 3;
    private const float PolicyInitialDelay = 0.5f;
    private const float PolicyMaxDelay = 4.0f;
    private const float PolicyReclaimTimeout = 2.0f;
    private const float PolicyResyncInterval = 1.0f;
    private const string RelayBaseUrl = "wss://proximity-room-relay.workers.dev";
    private const string RoomCode = "K7M9P2";
    private const byte TileBudgetFourPlayers = 24;
    private const byte TileBudgetTwoPlayers = 48;
    private const long ZeroAllocatedBytes = 0L;
    private const int ZeroOffset = 0;

    [Test]
    public void LobbyPacketCodec_RejoinSeatAndRejoinAck_RoundTripAndRejectInvalidFrames_WithZeroHeapAllocations()
    {
      byte[] buffer = new byte[LobbyPacketCodec.MaxControlFrameSize];
      RoomRejoinAck expectedAck = new() { AssignedPeerId = ProximityGameState.Player2Id , HostPeerId = ProximityGameState.Player1Id , MaxPlayerCount = ProximityGameState.MaxPlayerCount , Phase = LobbyRoomPhase.InMatch };

      // Warm up JIT
      LobbyPacketCodec.TryEncodeRejoinSeat(ProximityGameState.Player2Id , PacketHeader.CurrentProtocolVersion , buffer , out _);
      LobbyPacketCodec.TryDecodeRejoinSeat(buffer , out _ , out _);
      LobbyPacketCodec.TryEncodeRejoinAck(in expectedAck , buffer , out _);
      LobbyPacketCodec.TryDecodeRejoinAck(buffer , out _);

      long allocatedBefore = GC.GetAllocatedBytesForCurrentThread();

      bool encSeat = LobbyPacketCodec.TryEncodeRejoinSeat(ProximityGameState.Player2Id , PacketHeader.CurrentProtocolVersion , buffer , out int seatBytes);
      bool decSeat = LobbyPacketCodec.TryDecodeRejoinSeat(buffer.AsSpan(ZeroOffset , seatBytes) , out byte decodedSeat , out byte decodedProtocol);

      bool encAck = LobbyPacketCodec.TryEncodeRejoinAck(in expectedAck , buffer , out int ackBytes);
      bool decAck = LobbyPacketCodec.TryDecodeRejoinAck(buffer.AsSpan(ZeroOffset , ackBytes) , out RoomRejoinAck decodedAck);

      bool invalidSeatRejected = LobbyPacketCodec.TryEncodeRejoinSeat(InvalidSeatId , PacketHeader.CurrentProtocolVersion , buffer , out _);

      long allocatedBytes = GC.GetAllocatedBytesForCurrentThread() - allocatedBefore;

      Assert.That(allocatedBytes , Is.EqualTo(ZeroAllocatedBytes));
      Assert.That(encSeat && decSeat , Is.True);
      Assert.That(decodedSeat , Is.EqualTo(ProximityGameState.Player2Id));
      Assert.That(decodedProtocol , Is.EqualTo(PacketHeader.CurrentProtocolVersion));
      Assert.That(encAck && decAck , Is.True);
      Assert.That(decodedAck , Is.EqualTo(expectedAck));
      Assert.That(invalidSeatRejected , Is.False);
    }

    [Test]
    public void ReconnectPolicy_ComputeBackoffDelay_DoublesAndClampsDeterministically_WithZeroHeapAllocations()
    {
      ReconnectPolicy policy = new() { InitialRetryDelaySeconds = PolicyInitialDelay , MaxRetryDelaySeconds = PolicyMaxDelay , MaxReconnectAttempts = MaxRetriesThree , SeatReclaimTimeoutSeconds = PolicyReclaimTimeout , ResyncRetryIntervalSeconds = PolicyResyncInterval , MaxResyncRequests = MaxRetriesThree };

      policy.ComputeBackoffDelay(AttemptZero);

      long allocatedBefore = GC.GetAllocatedBytesForCurrentThread();

      float d0 = policy.ComputeBackoffDelay(AttemptZero);
      float d1 = policy.ComputeBackoffDelay(AttemptOne);
      float d2 = policy.ComputeBackoffDelay(AttemptTwo);
      float d5 = policy.ComputeBackoffDelay(AttemptFive);

      long allocatedBytes = GC.GetAllocatedBytesForCurrentThread() - allocatedBefore;

      Assert.That(allocatedBytes , Is.EqualTo(ZeroAllocatedBytes));
      Assert.That(d0 , Is.EqualTo(ExpectedBackoffHalfSecond));
      Assert.That(d1 , Is.EqualTo(ExpectedBackoffOneSecond));
      Assert.That(d2 , Is.EqualTo(ExpectedBackoffTwoSeconds));
      Assert.That(d5 , Is.EqualTo(ExpectedBackoffFourSeconds));
    }

    [Test]
    public void MatchReconnectController_DroppedConnectionMidMatch_AutoReconnectsReclaimsSeatAndResyncsSnapshot_WithZeroHeapAllocations()
    {
      WarmUpLifecycleHotPaths();

      InMemoryRoomRelayHub hub = new();
      using FakeRoomWebSocketClient ws1 = hub.CreateClient();
      using FakeRoomWebSocketClient ws2 = hub.CreateClient();
      using FakeRoomWebSocketClient ws3 = hub.CreateClient();
      using FakeRoomWebSocketClient ws4 = hub.CreateClient();

      CreateFourPlayerMatch(ws1 , ws2 , ws3 , ws4 , out WebSocketNetworkTransport t1 , out WebSocketNetworkTransport t2 , out WebSocketNetworkTransport t3 , out WebSocketNetworkTransport t4 , out ProximityPeerSession p1 , out ProximityPeerSession p2 , out ProximityPeerSession p3 , out ProximityPeerSession p4);

      MatchReconnectController c2 = new(ws2 , t2 , p2 , RelayBaseUrl , RoomCode.AsSpan() , ProximityGameState.Player2Id , ProximityGameState.Player1Id);
      c2.Activate();

      long allocatedBefore = GC.GetAllocatedBytesForCurrentThread();

      p1.TrySubmitLocalMove(CellZero , out _);
      PollOnlinePeers(p1 , c2 , p3 , p4);

      p2.TrySubmitLocalMove(CellOne , out _);
      PollOnlinePeers(p1 , c2 , p3 , p4);

      // Mid-match socket drop on Player 2
      ws2.Close();

      // Peers 3, 4, and 1 continue playing up to Tick 5 (now Player 2's turn)
      p3.TrySubmitLocalMove(CellTwo , out _);
      PollThreePeers(p1 , p3 , p4);

      p4.TrySubmitLocalMove(CellThree , out _);
      PollThreePeers(p1 , p3 , p4);

      p1.TrySubmitLocalMove(CellFour , out _);
      PollThreePeers(p1 , p3 , p4);

      // Player 2 auto-reconnects, reclaims Seat 2, triggers authoritative SnapshotResyncPacket, and recovers
      c2.Tick(FrameDeltaSeconds);
      c2.Tick(FrameDeltaSeconds);
      p1.Poll();
      c2.Tick(FrameDeltaSeconds);

      // Player 2 resumes gameplay without stalling the session
      bool resumedMoveAccepted = p2.TrySubmitLocalMove(CellFive , out _);
      PollOnlinePeers(p1 , c2 , p3 , p4);
      PollOnlinePeers(p1 , c2 , p3 , p4);

      ulong expectedHash = p1.CurrentStateHash;
      long allocatedBytes = GC.GetAllocatedBytesForCurrentThread() - allocatedBefore;

      Assert.That(allocatedBytes , Is.EqualTo(ZeroAllocatedBytes));
      Assert.That(resumedMoveAccepted , Is.True);
      Assert.That(c2.State , Is.EqualTo(SessionLifecycleState.Active));
      Assert.That(c2.LocalSeatId , Is.EqualTo(ProximityGameState.Player2Id));
      Assert.That(c2.Metrics.DisconnectCount , Is.EqualTo(ExpectedOneCount));
      Assert.That(c2.Metrics.ReconnectSuccessCount , Is.EqualTo(ExpectedOneCount));
      Assert.That(c2.Metrics.ResyncCompletedCount , Is.EqualTo(ExpectedOneCount));
      Assert.That(p2.CurrentState.SimulationTick , Is.EqualTo(ExpectedTickSix));
      Assert.That(p2.CurrentStateHash , Is.EqualTo(expectedHash));
      Assert.That(p3.CurrentStateHash , Is.EqualTo(expectedHash));
      Assert.That(p4.CurrentStateHash , Is.EqualTo(expectedHash));
      Assert.That(t2.DroppedFrameCount , Is.EqualTo(ExpectedZeroCount));
    }

    [Test]
    public void MatchReconnectController_AppPauseAndWebGlTabSuspend_RecoversMissedTurnsWithoutStalling_WithZeroHeapAllocations()
    {
      WarmUpLifecycleHotPaths();

      InMemoryRoomRelayHub hub = new();
      using FakeRoomWebSocketClient ws1 = hub.CreateClient();
      using FakeRoomWebSocketClient ws2 = hub.CreateClient();

      CreateTwoPlayerMatch(ws1 , ws2 , out WebSocketNetworkTransport t1 , out WebSocketNetworkTransport t2 , out ProximityPeerSession p1 , out ProximityPeerSession p2);

      MatchReconnectController c2 = new(ws2 , t2 , p2 , RelayBaseUrl , RoomCode.AsSpan() , ProximityGameState.Player2Id , ProximityGameState.Player1Id);
      c2.Activate();

      long allocatedBefore = GC.GetAllocatedBytesForCurrentThread();

      // 1. Android backgrounding where OS drops the socket while paused
      c2.NotifyApplicationPaused(true);
      ws2.Close();
      c2.Tick(PolicyInitialDelay);
      c2.Tick(PolicyInitialDelay);
      uint attemptsWhilePaused = c2.Metrics.ReconnectAttemptCount;

      p1.TrySubmitLocalMove(CellZero , out _);
      p1.Poll();

      // Resume -> auto-reconnects, reclaims Seat 2, and resyncs Tick 1
      c2.NotifyApplicationPaused(false);
      c2.Tick(FrameDeltaSeconds);
      p1.Poll();
      c2.Tick(FrameDeltaSeconds);

      bool p2MoveAfterPause = p2.TrySubmitLocalMove(CellOne , out _);
      p1.Poll();
      c2.Tick(FrameDeltaSeconds);

      // 2. WebGL tab suspension where socket remains open across hidden/visible transition
      c2.NotifyBrowserVisibilityChanged(true);
      p1.TrySubmitLocalMove(CellTwo , out _);
      p1.Poll();

      c2.NotifyBrowserVisibilityChanged(false);
      p1.Poll();
      c2.Tick(FrameDeltaSeconds);

      bool p2MoveAfterWebGlSuspend = p2.TrySubmitLocalMove(CellThree , out _);
      p1.Poll();
      c2.Tick(FrameDeltaSeconds);

      ulong expectedHash = p1.CurrentStateHash;
      long allocatedBytes = GC.GetAllocatedBytesForCurrentThread() - allocatedBefore;

      Assert.That(allocatedBytes , Is.EqualTo(ZeroAllocatedBytes));
      Assert.That(attemptsWhilePaused , Is.EqualTo(ExpectedZeroCount));
      Assert.That(p2MoveAfterPause , Is.True);
      Assert.That(p2MoveAfterWebGlSuspend , Is.True);
      Assert.That(c2.State , Is.EqualTo(SessionLifecycleState.Active));
      Assert.That(c2.Metrics.PauseCount , Is.EqualTo(ExpectedTwoCount));
      Assert.That(c2.Metrics.ResumeCount , Is.EqualTo(ExpectedTwoCount));
      Assert.That(c2.Metrics.ResyncCompletedCount , Is.EqualTo(ExpectedTwoCount));
      Assert.That(p1.CurrentState.SimulationTick , Is.EqualTo(ExpectedTickFour));
      Assert.That(p2.CurrentStateHash , Is.EqualTo(expectedHash));
    }

    [Test]
    public void MatchReconnectController_HostReconnectMidMatch_PreservesHostSeatAndBroadcastsDigestParity()
    {
      InMemoryRoomRelayHub hub = new();
      using FakeRoomWebSocketClient ws1 = hub.CreateClient();
      using FakeRoomWebSocketClient ws2 = hub.CreateClient();

      CreateTwoPlayerMatch(ws1 , ws2 , out WebSocketNetworkTransport t1 , out WebSocketNetworkTransport t2 , out ProximityPeerSession p1 , out ProximityPeerSession p2);

      MatchReconnectController c1 = new(ws1 , t1 , p1 , RelayBaseUrl , RoomCode.AsSpan() , ProximityGameState.Player1Id , ProximityGameState.Player1Id);
      c1.Activate();

      p1.TrySubmitLocalMove(CellZero , out _);
      p2.Poll();
      c1.Tick(FrameDeltaSeconds);

      // Host disconnects mid-match and reconnects
      ws1.Close();
      c1.Tick(FrameDeltaSeconds);
      c1.Tick(FrameDeltaSeconds);
      p2.Poll();

      Assert.That(c1.State , Is.EqualTo(SessionLifecycleState.Active));
      Assert.That(c1.LocalSeatId , Is.EqualTo(ProximityGameState.Player1Id));
      Assert.That(c1.HostSeatId , Is.EqualTo(ProximityGameState.Player1Id));
      Assert.That(c1.Metrics.ReconnectSuccessCount , Is.EqualTo(ExpectedOneCount));
      Assert.That(c1.Metrics.ResyncCompletedCount , Is.EqualTo(ExpectedOneCount));

      // Client plays next turn and host converges cleanly
      Assert.That(p2.TrySubmitLocalMove(CellOne , out _) , Is.True);
      c1.Tick(FrameDeltaSeconds);
      p2.Poll();

      Assert.That(p1.CurrentStateHash , Is.EqualTo(p2.CurrentStateHash));
    }

    [Test]
    public void MatchReconnectController_OccupiedSeatAndExhaustedRetries_FailsCleanlyWithBoundedBackoff()
    {
      InMemoryRoomRelayHub hub = new();
      using FakeRoomWebSocketClient ws1 = hub.CreateClient();
      using FakeRoomWebSocketClient ws2 = hub.CreateClient();
      using FakeRoomWebSocketClient wsIntruder = hub.CreateClient();

      CreateTwoPlayerMatch(ws1 , ws2 , out _ , out _ , out _ , out ProximityPeerSession p2);

      // Intruder attempts to reclaim Seat 2 while legitimate ws2 is still connected
      WebSocketNetworkTransport intruderTransport = new(wsIntruder , ProximityGameState.Player2Id);
      ReconnectPolicy tightPolicy = new() { InitialRetryDelaySeconds = PolicyInitialDelay , MaxRetryDelaySeconds = PolicyMaxDelay , MaxReconnectAttempts = MaxRetriesThree , SeatReclaimTimeoutSeconds = PolicyReclaimTimeout , ResyncRetryIntervalSeconds = PolicyResyncInterval , MaxResyncRequests = MaxRetriesThree };

      MatchReconnectController intruderController = new(wsIntruder , intruderTransport , p2 , RelayBaseUrl , RoomCode.AsSpan() , ProximityGameState.Player2Id , ProximityGameState.Player1Id , tightPolicy);
      intruderController.Activate();

      // Attempt 1 (immediate after detecting disconnect)
      intruderController.Tick(FrameDeltaSeconds);
      intruderController.Tick(FrameDeltaSeconds);
      Assert.That(intruderController.Metrics.LastError , Is.EqualTo(LobbyErrorCode.SeatUnavailable));
      Assert.That(intruderController.State , Is.EqualTo(SessionLifecycleState.Reconnecting));

      // Attempt 2 after 0.5s backoff
      intruderController.Tick(PolicyInitialDelay);
      Assert.That(intruderController.Metrics.ReconnectAttemptCount , Is.EqualTo(ExpectedTwoCount));

      // Attempt 3 after 1.0s backoff
      intruderController.Tick(ExpectedBackoffOneSecond);
      Assert.That(intruderController.Metrics.ReconnectAttemptCount , Is.EqualTo((uint)MaxRetriesThree));

      // Next retry after 2.0s exceeds MaxReconnectAttempts -> Failed
      intruderController.Tick(ExpectedBackoffTwoSeconds);
      Assert.That(intruderController.State , Is.EqualTo(SessionLifecycleState.Failed));
    }

    private static void CreateTwoPlayerMatch(FakeRoomWebSocketClient ws1 , FakeRoomWebSocketClient ws2 , out WebSocketNetworkTransport t1 , out WebSocketNetworkTransport t2 , out ProximityPeerSession p1 , out ProximityPeerSession p2)
    {
      RoomLobbyClient l1 = new(ws1);
      RoomLobbyClient l2 = new(ws2);

      l1.TryConnectAndJoin(RelayBaseUrl , RoomCode.AsSpan() , ProximityGameState.MinPlayerCount);
      l2.TryConnectAndJoin(RelayBaseUrl , RoomCode.AsSpan() , ProximityGameState.MinPlayerCount);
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

      l1.TryCreateMatchTransport(out t1);
      l2.TryCreateMatchTransport(out t2);

      MatchHandshakePacket hs = l1.ReceivedMatchHandshake;
      p1 = new(new() , t1 , hs.HostPlayerId , DigestIntervalOneTick);
      p2 = new(new() , t2 , hs.HostPlayerId , DigestIntervalOneTick);

      p1.StartHostMatch(hs.MatchSeed , hs.PlayerCount);
      p2.Poll();
    }

    private static void CreateFourPlayerMatch(FakeRoomWebSocketClient ws1 , FakeRoomWebSocketClient ws2 , FakeRoomWebSocketClient ws3 , FakeRoomWebSocketClient ws4 , out WebSocketNetworkTransport t1 , out WebSocketNetworkTransport t2 , out WebSocketNetworkTransport t3 , out WebSocketNetworkTransport t4 , out ProximityPeerSession p1 , out ProximityPeerSession p2 , out ProximityPeerSession p3 , out ProximityPeerSession p4)
    {
      RoomLobbyClient l1 = new(ws1);
      RoomLobbyClient l2 = new(ws2);
      RoomLobbyClient l3 = new(ws3);
      RoomLobbyClient l4 = new(ws4);

      l1.TryConnectAndJoin(RelayBaseUrl , RoomCode.AsSpan() , ProximityGameState.MaxPlayerCount);
      l2.TryConnectAndJoin(RelayBaseUrl , RoomCode.AsSpan() , ProximityGameState.MaxPlayerCount);
      l3.TryConnectAndJoin(RelayBaseUrl , RoomCode.AsSpan() , ProximityGameState.MaxPlayerCount);
      l4.TryConnectAndJoin(RelayBaseUrl , RoomCode.AsSpan() , ProximityGameState.MaxPlayerCount);

      PollLobby(l1 , l2 , l3 , l4);
      PollLobby(l1 , l2 , l3 , l4);

      l1.TrySetReady(true);
      l2.TrySetReady(true);
      l3.TrySetReady(true);
      l4.TrySetReady(true);
      PollLobby(l1 , l2 , l3 , l4);

      l1.TryDispatchMatchHandshake(MatchSeed , TileBudgetFourPlayers , requireAllReady : true , out _);
      PollLobby(l1 , l2 , l3 , l4);

      l1.TryCreateMatchTransport(out t1);
      l2.TryCreateMatchTransport(out t2);
      l3.TryCreateMatchTransport(out t3);
      l4.TryCreateMatchTransport(out t4);

      MatchHandshakePacket hs = l1.ReceivedMatchHandshake;
      p1 = new(new() , t1 , hs.HostPlayerId , DigestIntervalOneTick);
      p2 = new(new() , t2 , hs.HostPlayerId , DigestIntervalOneTick);
      p3 = new(new() , t3 , hs.HostPlayerId , DigestIntervalOneTick);
      p4 = new(new() , t4 , hs.HostPlayerId , DigestIntervalOneTick);

      p1.StartHostMatch(hs.MatchSeed , hs.PlayerCount);
      p2.Poll();
      p3.Poll();
      p4.Poll();
    }

    private static void PollLobby(RoomLobbyClient l1 , RoomLobbyClient l2 , RoomLobbyClient l3 , RoomLobbyClient l4)
    {
      l1.Poll();
      l2.Poll();
      l3.Poll();
      l4.Poll();
    }

    private static void PollOnlinePeers(ProximityPeerSession p1 , MatchReconnectController c2 , ProximityPeerSession p3 , ProximityPeerSession p4)
    {
      p1.Poll();
      c2.Tick(FrameDeltaSeconds);
      p3.Poll();
      p4.Poll();
    }

    private static void PollThreePeers(ProximityPeerSession p1 , ProximityPeerSession p3 , ProximityPeerSession p4)
    {
      p1.Poll();
      p3.Poll();
      p4.Poll();
    }

    private static void WarmUpLifecycleHotPaths()
    {
      InMemoryRoomRelayHub hub = new();
      using FakeRoomWebSocketClient ws1 = hub.CreateClient();
      using FakeRoomWebSocketClient ws2 = hub.CreateClient();

      CreateTwoPlayerMatch(ws1 , ws2 , out _ , out WebSocketNetworkTransport t2 , out ProximityPeerSession p1 , out ProximityPeerSession p2);

      MatchReconnectController c2 = new(ws2 , t2 , p2 , RelayBaseUrl , RoomCode.AsSpan() , ProximityGameState.Player2Id , ProximityGameState.Player1Id);
      c2.Activate();

      p1.TrySubmitLocalMove(CellZero , out _);
      c2.Tick(FrameDeltaSeconds);
      ws2.Close();
      c2.Tick(FrameDeltaSeconds);
      c2.Tick(FrameDeltaSeconds);
      p1.Poll();
      c2.Tick(FrameDeltaSeconds);
      c2.NotifyApplicationPaused(true);
      c2.NotifyApplicationPaused(false);
      p1.Poll();
      c2.Tick(FrameDeltaSeconds);
    }
  }
}