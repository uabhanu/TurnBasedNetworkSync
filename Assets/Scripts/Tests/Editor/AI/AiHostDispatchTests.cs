namespace Tests.Editor.AI
{
  using Lobby;
  using NUnit.Framework;
  using Runtime.Commands;
  using Runtime.Lobby;
  using Runtime.State;
  using Runtime.Transport;
  using System;

  [TestFixture]
  public sealed class AiHostDispatchTests
  {
    private const byte CellOne = 1;
    private const byte CellTwo = 2;
    private const byte CellZero = 0;
    private const uint DigestIntervalOneTick = 1u;
    private const uint ExpectedCommandsTwo = 2u;
    private const float ExpectedRemainingAfterOneStep = 0.35f;
    private const uint ExpectedTickOne = 1u;
    private const uint ExpectedTickThree = 3u;
    private const uint ExpectedTickTwo = 2u;
    private const uint ExpectedZeroCount = 0u;
    private const float FloatTolerance = 0.001f;
    private const float FullDelayStepSeconds = 0.6f;
    private const uint LateCommandIdZero = 0u;
    private const uint MatchSeed = 61234u;
    private const float NearCompleteDelaySeconds = 0.5f;
    private const float PacingDelaySeconds = 0.6f;
    private const float PartialStepSeconds = 0.25f;
    private const string RelayBaseUrl = "wss://proximity-room-relay.workers.dev";
    private const string RoomCode = "B7N4Q9";
    private const byte ThreePlayers = 3;
    private const uint TickZero = 0u;
    private const byte TileBudgetThreePlayers = 32;
    private const byte TileBudgetTwoPlayers = 48;
    private const byte TwoPlayers = 2;
    private const long ZeroAllocatedBytes = 0L;
    private const float ZeroDelaySeconds = 0.0f;

    [Test]
    public void TickAi_RespectsNaturalTurnPacingDelayAndResetsBetweenConsecutiveAiTurns_WithZeroHeapAllocations()
    {
      WarmUpOfflineAiHotPaths();

      ProximityPeerSession session = new(new() , aiTurnDelaySeconds : PacingDelaySeconds);
      session.StartSinglePlayerMatch(MatchSeed , ThreePlayers);

      long allocatedBefore = GC.GetAllocatedBytesForCurrentThread();

      // Human P1 plays Tick 0 -> AI P2 turn
      bool p1Moved = session.TrySubmitLocalMove(CellZero , out _);

      bool p2Step1 = session.TickAi(PartialStepSeconds);
      float remainingAfterStep1 = session.PendingAiTurnRemainingSeconds;
      bool p2Step2 = session.TickAi(PartialStepSeconds);
      bool p2Dispatched = session.TickAi(PartialStepSeconds , out PlaceTileCommand p2Command , out _);
      uint tickAfterP2 = session.CurrentState.SimulationTick;

      // Consecutive AI P3 must start a fresh full pacing window (no spillover)
      bool p3Step1 = session.TickAi(PartialStepSeconds);
      bool p3Dispatched = session.TickAi(FullDelayStepSeconds , out PlaceTileCommand p3Command , out _);
      uint tickAfterP3 = session.CurrentState.SimulationTick;

      // Back to Human P1 -> TickAi must not act
      bool humanTurnBlocked = session.TickAi(FullDelayStepSeconds);

      long allocatedBytes = GC.GetAllocatedBytesForCurrentThread() - allocatedBefore;

      Assert.That(allocatedBytes , Is.EqualTo(ZeroAllocatedBytes));
      Assert.That(p1Moved , Is.True);
      Assert.That(p2Step1 , Is.False);
      Assert.That(remainingAfterStep1 , Is.EqualTo(ExpectedRemainingAfterOneStep).Within(FloatTolerance));
      Assert.That(p2Step2 , Is.False);
      Assert.That(p2Dispatched , Is.True);
      Assert.That(p2Command.PlayerId , Is.EqualTo(ProximityGameState.Player2Id));
      Assert.That(tickAfterP2 , Is.EqualTo(ExpectedTickTwo));
      Assert.That(p3Step1 , Is.False);
      Assert.That(p3Dispatched , Is.True);
      Assert.That(p3Command.PlayerId , Is.EqualTo(ProximityGameState.Player3Id));
      Assert.That(tickAfterP3 , Is.EqualTo(ExpectedTickThree));
      Assert.That(humanTurnBlocked , Is.False);
      Assert.That(session.CurrentState.ActivePlayerId , Is.EqualTo(ProximityGameState.Player1Id));
      Assert.That(session.CurrentState.Owners[p2Command.CellIndex] , Is.EqualTo(ProximityGameState.Player2Id));
      Assert.That(session.CurrentState.Owners[p3Command.CellIndex] , Is.EqualTo(ProximityGameState.Player3Id));
    }

    [Test]
    public void TickAi_OnlineMixedRoom_HostBroadcastsStandardCommandPacketAndClientNeverDispatches_WithZeroHeapAllocations()
    {
      WarmUpOnlineAiHotPaths();

      InMemoryRoomRelayHub hub = new();
      using FakeRoomWebSocketClient ws1 = hub.CreateClient();
      using FakeRoomWebSocketClient ws2 = hub.CreateClient();

      SetupTwoHumansOneAiOnlineSessions(ws1 , ws2 , out ProximityPeerSession host , out ProximityPeerSession client);

      long allocatedBefore = GC.GetAllocatedBytesForCurrentThread();

      // Human P1 -> Human P2 -> AI P3
      bool p1Moved = host.TrySubmitLocalMove(CellZero , out _);
      client.Poll();
      host.Poll();

      bool p2Moved = client.TrySubmitLocalMove(CellOne , out _);
      host.Poll();
      client.Poll();

      // Even with zero delay configured on client, non-host must never synthesize AI commands
      bool clientTriedDispatch = client.TickAi(FullDelayStepSeconds);

      // Host paces naturally then broadcasts standard CommandPacket for AI Seat 3
      bool hostEarly = host.TickAi(PartialStepSeconds);
      bool hostDispatched = host.TickAi(FullDelayStepSeconds , out PlaceTileCommand aiCommand , out _);

      client.Poll();
      host.Poll();

      ulong hostHash = host.CurrentStateHash;
      ulong clientHash = client.CurrentStateHash;
      long allocatedBytes = GC.GetAllocatedBytesForCurrentThread() - allocatedBefore;

      Assert.That(allocatedBytes , Is.EqualTo(ZeroAllocatedBytes));
      Assert.That(p1Moved && p2Moved , Is.True);
      Assert.That(clientTriedDispatch , Is.False);
      Assert.That(hostEarly , Is.False);
      Assert.That(hostDispatched , Is.True);
      Assert.That(aiCommand.PlayerId , Is.EqualTo(ProximityGameState.Player3Id));
      Assert.That(host.CurrentState.SimulationTick , Is.EqualTo(ExpectedTickThree));
      Assert.That(client.CurrentState.SimulationTick , Is.EqualTo(ExpectedTickThree));
      Assert.That(clientHash , Is.EqualTo(hostHash));
      Assert.That(host.Metrics.CommandsSent , Is.EqualTo(ExpectedCommandsTwo));
      Assert.That(client.Metrics.CommandsReceived , Is.EqualTo(ExpectedCommandsTwo));
      Assert.That(host.Metrics.DesyncCount , Is.EqualTo(ExpectedZeroCount));
      Assert.That(client.Metrics.DesyncCount , Is.EqualTo(ExpectedZeroCount));
      Assert.That(host.CurrentState.Owners[aiCommand.CellIndex] , Is.EqualTo(ProximityGameState.Player3Id));
      Assert.That(client.CurrentState.Owners[aiCommand.CellIndex] , Is.EqualTo(ProximityGameState.Player3Id));
    }

    [Test]
    public void TickAi_ResetsPacingOnRollbackStateChangeAndBlocksWhenOfflineHostDisconnected()
    {
      // 1. State rollback resets partial AI pacing timer cleanly
      ProximityPeerSession offline = new(new() , aiTurnDelaySeconds : PacingDelaySeconds);
      offline.StartSinglePlayerMatch(MatchSeed , TwoPlayers);
      byte p1TileValue = offline.CurrentState.NextTileValue;
      Assert.That(offline.TrySubmitLocalMove(CellZero , out _) , Is.True);

      Assert.That(offline.TickAi(NearCompleteDelaySeconds) , Is.False);

      // Inject late command at Tick 0 changing board state hash while still on Tick 1 / AI P2
      PlaceTileCommand lateCommand = new() { CommandId = LateCommandIdZero , TargetTick = TickZero , PlayerId = ProximityGameState.Player1Id , CellIndex = CellTwo , TileValue = p1TileValue };
      Assert.That(offline.TrySubmitLocalCommand(in lateCommand , out bool didRollback) , Is.True);
      Assert.That(didRollback , Is.True);

      // Partial step after rollback must not fire immediately because hash change reset elapsed time
      Assert.That(offline.TickAi(PartialStepSeconds) , Is.False);
      Assert.That(offline.TickAi(FullDelayStepSeconds , out PlaceTileCommand postRollbackAi , out _) , Is.True);
      Assert.That(postRollbackAi.PlayerId , Is.EqualTo(ProximityGameState.Player2Id));

      // 2. Online host does not dispatch AI while transport is disconnected
      InMemoryRoomRelayHub hub = new();
      using FakeRoomWebSocketClient wsHost = hub.CreateClient();
      RoomLobbyClient lobby = new(wsHost);
      lobby.TryConnectAndJoin(RelayBaseUrl , RoomCode.AsSpan() , TwoPlayers);
      lobby.Poll();
      lobby.Poll();
      lobby.TryDispatchMatchHandshake(MatchSeed , TileBudgetTwoPlayers , requireAllReady : false , out _ , fillEmptySeatsWithAi : true);
      lobby.Poll();
      lobby.TryCreateMatchTransport(out WebSocketNetworkTransport hostTransport);

      MatchHandshakePacket hs = lobby.ReceivedMatchHandshake;
      ProximityPeerSession onlineHost = new(new() , hostTransport , hs.HostPlayerId , DigestIntervalOneTick , ZeroDelaySeconds);
      onlineHost.StartHostMatch(hs.MatchSeed , hs.PlayerCount , hs.TileBudget , default , hs.AiSeatMask);

      Assert.That(onlineHost.TrySubmitLocalMove(CellZero , out _) , Is.True);
      Assert.That(onlineHost.CurrentState.SimulationTick , Is.EqualTo(ExpectedTickOne));

      wsHost.Close();
      Assert.That(onlineHost.TickAi(FullDelayStepSeconds) , Is.False);
      Assert.That(onlineHost.CurrentState.SimulationTick , Is.EqualTo(ExpectedTickOne));
    }

    private static void SetupTwoHumansOneAiOnlineSessions(FakeRoomWebSocketClient ws1 , FakeRoomWebSocketClient ws2 , out ProximityPeerSession host , out ProximityPeerSession client)
    {
      RoomLobbyClient l1 = new(ws1);
      RoomLobbyClient l2 = new(ws2);

      l1.TryConnectAndJoin(RelayBaseUrl , RoomCode.AsSpan() , ThreePlayers);
      l2.TryConnectAndJoin(RelayBaseUrl , RoomCode.AsSpan() , ThreePlayers);
      l1.Poll();
      l2.Poll();
      l1.Poll();
      l2.Poll();

      l1.TrySetReady(true);
      l2.TrySetReady(true);
      l1.Poll();
      l2.Poll();

      l1.TryDispatchMatchHandshake(MatchSeed , TileBudgetThreePlayers , requireAllReady : true , out _ , fillEmptySeatsWithAi : true);
      l1.Poll();
      l2.Poll();

      l1.TryCreateMatchTransport(out WebSocketNetworkTransport t1);
      l2.TryCreateMatchTransport(out WebSocketNetworkTransport t2);

      MatchHandshakePacket hs = l1.ReceivedMatchHandshake;
      host = new(new() , t1 , hs.HostPlayerId , DigestIntervalOneTick , PacingDelaySeconds);
      client = new(new() , t2 , hs.HostPlayerId , DigestIntervalOneTick , ZeroDelaySeconds);

      host.StartHostMatch(hs.MatchSeed , hs.PlayerCount , hs.TileBudget , default , hs.AiSeatMask);
      client.Poll();
    }

    private static void WarmUpOfflineAiHotPaths()
    {
      ProximityPeerSession session = new(new() , aiTurnDelaySeconds : PacingDelaySeconds);
      session.StartSinglePlayerMatch(MatchSeed , ThreePlayers);
      session.TrySubmitLocalMove(CellZero , out _);
      session.TickAi(PartialStepSeconds);
      session.TickAi(FullDelayStepSeconds , out _ , out _);
    }

    private static void WarmUpOnlineAiHotPaths()
    {
      InMemoryRoomRelayHub hub = new();
      using FakeRoomWebSocketClient ws1 = hub.CreateClient();
      using FakeRoomWebSocketClient ws2 = hub.CreateClient();

      SetupTwoHumansOneAiOnlineSessions(ws1 , ws2 , out ProximityPeerSession host , out ProximityPeerSession client);
      host.TrySubmitLocalMove(CellZero , out _);
      client.Poll();
      host.Poll();
      client.TrySubmitLocalMove(CellOne , out _);
      host.Poll();
      client.Poll();
      client.TickAi(FullDelayStepSeconds);
      host.TickAi(PartialStepSeconds);
      host.TickAi(FullDelayStepSeconds , out _ , out _);
      client.Poll();
      host.Poll();
    }
  }
}