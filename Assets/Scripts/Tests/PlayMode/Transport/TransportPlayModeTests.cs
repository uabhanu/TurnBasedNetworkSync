namespace Tests.PlayMode.Transport
{
  using NUnit.Framework;
  using Runtime.Lobby;
  using Runtime.State;
  using Runtime.Transport;
  using System;
  using System.Collections;
  using UnityEngine;
  using UnityEngine.TestTools;

  [TestFixture]
  public sealed class TransportPlayModeTests
  {
    private const byte CellFive = 5;
    private const byte CellFour = 4;
    private const byte CellOne = 1;
    private const byte CellThree = 3;
    private const byte CellTwo = 2;
    private const byte CellZero = 0;
    private const uint CorruptedSeed = 88442u;
    private const uint DigestIntervalOneTick = 1u;
    private const uint ExpectedOneCount = 1u;
    private const uint ExpectedTickFour = 4u;
    private const uint ExpectedTickThree = 3u;
    private const uint ExpectedTickTwo = 2u;
    private const int LatencyTwoFrames = 2;
    private const uint MatchSeed = 60602u;
    private const int MaxWaitFrames = 30;
    private const string ObserverObjectName = "Phase3SessionLifecycleObserver";
    private const string RelayBaseUrl = "wss://proximity-room-relay.workers.dev";
    private const string RoomCode = "K7M9P2";
    private const int StartFrame = 0;
    private const byte TileBudgetFourPlayers = 24;
    private const byte TileBudgetTwoPlayers = 48;
    private const int ZeroCount = 0;

    private GameObject _observerHostObject;

    [TearDown]
    public void TearDown()
    {
      if(_observerHostObject != null)
      {
        UnityEngine.Object.DestroyImmediate(_observerHostObject);
        _observerHostObject = null;
      }
    }

    [UnityTest]
    public IEnumerator FourPeerOnlineMatch_OverImpairedPlayModeRelay_ConvergesAcrossUnityFrames()
    {
      InMemoryPlayModeRelayHub hub = new(LatencyTwoFrames);
      using FakePlayModeWebSocketClient ws1 = hub.CreateClient();
      using FakePlayModeWebSocketClient ws2 = hub.CreateClient();
      using FakePlayModeWebSocketClient ws3 = hub.CreateClient();
      using FakePlayModeWebSocketClient ws4 = hub.CreateClient();

      CreateFourPlayerMatch(ws1 , ws2 , ws3 , ws4 , out ProximityPeerSession p1 , out ProximityPeerSession p2 , out ProximityPeerSession p3 , out ProximityPeerSession p4);
      ProximityPeerSession[] peers = { p1 , p2 , p3 , p4 };

      yield return PumpPlayModeFrames(hub , peers);

      Assert.That(p1.TrySubmitLocalMove(CellZero , out _) , Is.True);
      yield return PumpPlayModeFrames(hub , peers);

      Assert.That(p2.TrySubmitLocalMove(CellOne , out _) , Is.True);
      yield return PumpPlayModeFrames(hub , peers);

      Assert.That(p3.TrySubmitLocalMove(CellTwo , out _) , Is.True);
      yield return PumpPlayModeFrames(hub , peers);

      Assert.That(p4.TrySubmitLocalMove(CellThree , out _) , Is.True);
      yield return PumpPlayModeFrames(hub , peers);

      ulong expectedHash = p1.CurrentStateHash;
      Assert.That(p1.CurrentState.SimulationTick , Is.EqualTo(ExpectedTickFour));
      Assert.That(p2.CurrentStateHash , Is.EqualTo(expectedHash));
      Assert.That(p3.CurrentStateHash , Is.EqualTo(expectedHash));
      Assert.That(p4.CurrentStateHash , Is.EqualTo(expectedHash));
    }

    [UnityTest]
    public IEnumerator SessionLifecycleObserver_MidMatchDisconnectAndPause_RecoversSeatAndSnapshotAcrossUnityFrames()
    {
      InMemoryPlayModeRelayHub hub = new();
      using FakePlayModeWebSocketClient ws1 = hub.CreateClient();
      using FakePlayModeWebSocketClient ws2 = hub.CreateClient();

      CreateTwoPlayerMatch(ws1 , ws2 , out _ , out WebSocketNetworkTransport t2 , out ProximityPeerSession p1 , out ProximityPeerSession p2);

      MatchReconnectController controller = new(ws2 , t2 , p2 , RelayBaseUrl , RoomCode.AsSpan() , ProximityGameState.Player2Id , ProximityGameState.Player1Id);
      controller.Activate();

      _observerHostObject = new(ObserverObjectName);
      SessionLifecycleObserver observer = _observerHostObject.AddComponent<SessionLifecycleObserver>();
      observer.Bind(controller);

      yield return null;

      // Drop Peer 2 mid-match while Host plays Tick 0
      ws2.Close();
      Assert.That(p1.TrySubmitLocalMove(CellZero , out _) , Is.True);
      p1.Poll();

      // Let SessionLifecycleObserver.Update() drive reconnect, seat reclaim, and authoritative snapshot recovery
      for(int frame = StartFrame ; frame < MaxWaitFrames ; frame++)
      {
        yield return null;
        p1.Poll();
        if(controller.State == SessionLifecycleState.Active && p2.CurrentState.SimulationTick == ExpectedOneCount) { break; }
      }

      Assert.That(controller.State , Is.EqualTo(SessionLifecycleState.Active));
      Assert.That(controller.Metrics.ReconnectSuccessCount , Is.EqualTo(ExpectedOneCount));
      Assert.That(p2.CurrentStateHash , Is.EqualTo(p1.CurrentStateHash));

      // Pause/resume recovery across Unity frames
      Assert.That(p2.TrySubmitLocalMove(CellOne , out _) , Is.True);
      yield return null;
      p1.Poll();

      controller.NotifyApplicationPaused(true);
      yield return null;

      Assert.That(p1.TrySubmitLocalMove(CellTwo , out _) , Is.True);
      p1.Poll();

      controller.NotifyApplicationPaused(false);
      for(int frame = StartFrame ; frame < MaxWaitFrames ; frame++)
      {
        yield return null;
        p1.Poll();
        if(controller.State == SessionLifecycleState.Active && p2.CurrentState.SimulationTick == ExpectedTickThree) { break; }
      }

      Assert.That(controller.State , Is.EqualTo(SessionLifecycleState.Active));
      Assert.That(p2.CurrentState.SimulationTick , Is.EqualTo(ExpectedTickThree));
      Assert.That(p2.CurrentStateHash , Is.EqualTo(p1.CurrentStateHash));

      // Peer 2 plays Tick 3 cleanly after recovery
      Assert.That(p2.TrySubmitLocalMove(CellThree , out _) , Is.True);
      yield return null;
      p1.Poll();

      Assert.That(p1.CurrentState.SimulationTick , Is.EqualTo(ExpectedTickFour));
      Assert.That(p1.CurrentStateHash , Is.EqualTo(p2.CurrentStateHash));
      observer.Unbind();
    }

    [UnityTest]
    public IEnumerator DesyncRecovery_MidMatchHashMismatch_RestoresAuthoritativeSnapshotAcrossUnityFrames()
    {
      InMemoryPlayModeRelayHub hub = new(LatencyTwoFrames);
      using FakePlayModeWebSocketClient ws1 = hub.CreateClient();
      using FakePlayModeWebSocketClient ws2 = hub.CreateClient();

      CreateTwoPlayerMatch(ws1 , ws2 , out _ , out _ , out ProximityPeerSession p1 , out ProximityPeerSession p2);
      ProximityPeerSession[] peers = { p1 , p2 };

      yield return PumpPlayModeFrames(hub , peers);

      Assert.That(p1.TrySubmitLocalMove(CellZero , out _) , Is.True);
      yield return PumpPlayModeFrames(hub , peers);

      Assert.That(p2.TrySubmitLocalMove(CellOne , out _) , Is.True);
      yield return PumpPlayModeFrames(hub , peers);

      // Force a 64-bit hash divergence on Peer 2 at Tick 2
      ProximityPeerSession divergedSource = new(new());
      divergedSource.StartOfflineMatch(CorruptedSeed , ProximityGameState.MinPlayerCount);
      divergedSource.TrySubmitLocalMove(CellFour , out _);
      divergedSource.TrySubmitLocalMove(CellFive , out _);
      ProximityGameState divergedState = divergedSource.CurrentState;

      p2.Reconciler.ApplyAuthoritativeSnapshot(in divergedState);
      Assert.That(p2.CurrentStateHash , Is.Not.EqualTo(p1.CurrentStateHash));

      Assert.That(p2.TryBroadcastStateHashDigest(TransportDeliveryMode.Reliable) , Is.True);
      yield return PumpPlayModeFrames(hub , peers);

      Assert.That(p1.Metrics.DesyncCount , Is.GreaterThanOrEqualTo(ExpectedOneCount));
      Assert.That(p1.Metrics.SnapshotsSent , Is.GreaterThanOrEqualTo(ExpectedOneCount));
      Assert.That(p2.Metrics.SnapshotsApplied , Is.GreaterThanOrEqualTo(ExpectedOneCount));
      Assert.That(p2.Metrics.Status , Is.EqualTo(SessionSyncStatus.Synchronised));
      Assert.That(p2.CurrentState.SimulationTick , Is.EqualTo(ExpectedTickTwo));
      Assert.That(p2.CurrentStateHash , Is.EqualTo(p1.CurrentStateHash));
    }

    [UnityTest]
    public IEnumerator OfflineFallback_NullTransportLocalMatch_CompletesTurnsAcrossUnityFramesWithoutErrors()
    {
      ProximityPeerSession offlineSession = new(new());
      offlineSession.StartOfflineMatch(MatchSeed , ProximityGameState.MinPlayerCount);

      yield return null;

      Assert.That(offlineSession.IsOnline , Is.False);
      Assert.That(offlineSession.TrySubmitLocalMove(CellZero , out _) , Is.True);
      yield return null;

      Assert.That(offlineSession.TrySubmitLocalMove(CellOne , out _) , Is.True);
      yield return null;

      Assert.That(offlineSession.Poll() , Is.EqualTo(ZeroCount));
      Assert.That(offlineSession.TryBroadcastStateHashDigest() , Is.False);
      Assert.That(offlineSession.CurrentState.SimulationTick , Is.EqualTo(ExpectedTickTwo));
    }

    private static IEnumerator PumpPlayModeFrames(InMemoryPlayModeRelayHub hub , ProximityPeerSession[] peers)
    {
      for(int frame = StartFrame ; frame < MaxWaitFrames ; frame++)
      {
        yield return null;
        hub.AdvanceFrame();

        int processed = ZeroCount;
        for(int i = StartFrame ; i < peers.Length ; i++) { processed += peers[i].Poll(); }

        if(hub.DelayedFrameCount == ZeroCount && processed == ZeroCount) { break; }
      }
    }

    private static void CreateTwoPlayerMatch(FakePlayModeWebSocketClient ws1 , FakePlayModeWebSocketClient ws2 , out WebSocketNetworkTransport t1 , out WebSocketNetworkTransport t2 , out ProximityPeerSession p1 , out ProximityPeerSession p2)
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

    private static void CreateFourPlayerMatch(FakePlayModeWebSocketClient ws1 , FakePlayModeWebSocketClient ws2 , FakePlayModeWebSocketClient ws3 , FakePlayModeWebSocketClient ws4 , out ProximityPeerSession p1 , out ProximityPeerSession p2 , out ProximityPeerSession p3 , out ProximityPeerSession p4)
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

      l1.TryCreateMatchTransport(out WebSocketNetworkTransport t1);
      l2.TryCreateMatchTransport(out WebSocketNetworkTransport t2);
      l3.TryCreateMatchTransport(out WebSocketNetworkTransport t3);
      l4.TryCreateMatchTransport(out WebSocketNetworkTransport t4);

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
  }
}