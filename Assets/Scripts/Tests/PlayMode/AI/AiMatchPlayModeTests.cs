namespace Tests.PlayMode.AI
{
  using NUnit.Framework;
  using Runtime.Commands;
  using Runtime.Lobby;
  using Runtime.State;
  using Runtime.Transport;
  using System;
  using System.Collections;
  using Transport;
  using UnityEngine.TestTools;

  [TestFixture]
  public sealed class AiMatchPlayModeTests
  {
    private const float AiTurnDelaySeconds = 0.03f;
    private const uint CorruptedSeed = 81123u;
    private const uint DigestIntervalOneTick = 1u;
    private const byte EightHoles = 8;
    private const uint ExpectedOneCount = 1u;
    private const uint ExpectedZeroCount = 0u;
    private const byte FourPlayers = 4;
    private const float FrameDeltaSeconds = 0.02f;
    private const byte InvalidCell = byte.MaxValue;
    private const int LatencyTwoFrames = 2;
    private const uint MatchSeed = 51509u;
    private const int MaxOnlineWaitFrames = 200;
    private const int MaxPlayModeFrames = 400;
    private const int OneStep = 1;
    private const int PlayerArraySize = ProximityGameState.MaxPlayerCount + 1;
    private const string RelayBaseUrl = "wss://proximity-room-relay.workers.dev";
    private const string RoomCode = "R8V4M2";
    private const byte SixteenHoles = 16;
    private const int StartFrame = 0;
    private const uint TargetTickMidMatch = 6u;
    private const uint TargetTickNine = 9u;
    private const uint TargetTickTwelve = 12u;
    private const byte ThreePlayers = 3;
    private const byte TileBudgetFourPlayers = 24;
    private const byte TileBudgetThreePlayers = 32;
    private const int ZeroCount = 0;
    private const float ZeroDelaySeconds = 0.0f;

    [UnityTest]
    public IEnumerator SinglePlayerFourPlayerMatch_WithHolesAndNaturalPacing_CompletesAcrossUnityFrames()
    {
      MatchRulesConfig rules = MatchRulesConfig.Create(randomTurns : false , enableHoles : true , SixteenHoles , SixteenHoles);
      ProximityPeerSession session = new(new() , aiTurnDelaySeconds : AiTurnDelaySeconds);
      session.StartSinglePlayerMatch(MatchSeed , FourPlayers , ProximityGameState.UnlimitedTileBudget , rules);

      int[] turnsPerPlayer = new int[PlayerArraySize];
      int[] tileSums = new int[PlayerArraySize];
      int pacedWaitFrames = ZeroCount;

      for(int frame = StartFrame ; frame < MaxPlayModeFrames ; frame++)
      {
        yield return null;

        ProximityGameState state = session.CurrentState;
        if(state.MatchPhase == MatchPhase.Completed) { break; }

        if(session.IsActivePlayerAi)
        {
          if(session.TickAi(FrameDeltaSeconds , out PlaceTileCommand aiCmd , out _))
          {
            turnsPerPlayer[aiCmd.PlayerId] += OneStep;
            tileSums[aiCmd.PlayerId] += aiCmd.TileValue;
          }
          else { pacedWaitFrames += OneStep; }
        }
        else
        {
          byte cell = FindFirstEmptyCell(in state);
          Assert.That(cell , Is.Not.EqualTo(InvalidCell));
          byte tileValue = state.NextTileValue;
          Assert.That(session.TrySubmitLocalMove(cell , out _) , Is.True);
          turnsPerPlayer[ProximityGameState.Player1Id] += OneStep;
          tileSums[ProximityGameState.Player1Id] += tileValue;
        }
      }

      ProximityGameState finalState = session.CurrentState;
      int expectedTilesPerPlayer = (ProximityGameState.TotalCells - SixteenHoles) / FourPlayers;

      Assert.That(finalState.MatchPhase , Is.EqualTo(MatchPhase.Completed));
      Assert.That(pacedWaitFrames , Is.GreaterThanOrEqualTo(expectedTilesPerPlayer));
      Assert.That(CountCellsWithOwner(in finalState , ProximityGameState.HoleOwner) , Is.EqualTo(SixteenHoles));

      int expectedSum = tileSums[ProximityGameState.Player1Id];
      for(byte seat = ProximityGameState.Player1Id ; seat <= FourPlayers ; seat++)
      {
        Assert.That(turnsPerPlayer[seat] , Is.EqualTo(expectedTilesPerPlayer));
        Assert.That(tileSums[seat] , Is.EqualTo(expectedSum));
      }
    }

    [UnityTest]
    public IEnumerator MixedOnlineMatch_TwoHumansAndOneAi_OverImpairedPlayModeRelay_ConvergesAcrossUnityFrames()
    {
      InMemoryPlayModeRelayHub hub = new(LatencyTwoFrames);
      using FakePlayModeWebSocketClient ws1 = hub.CreateClient();
      using FakePlayModeWebSocketClient ws2 = hub.CreateClient();

      MatchRulesConfig rules = MatchRulesConfig.Create(randomTurns : false , enableHoles : true , EightHoles , EightHoles);
      CreateMixedOnlineTwoHumanMatch(ws1 , ws2 , ThreePlayers , rules , out ProximityPeerSession host , out ProximityPeerSession client);

      yield return PumpRelayFrames(hub , host , client);

      int aiMovesDispatched = ZeroCount;
      bool clientDispatchedAi = false;

      for(int frame = StartFrame ; frame < MaxOnlineWaitFrames ; frame++)
      {
        yield return null;
        hub.AdvanceFrame();
        host.Poll();
        client.Poll();

        if(host.CurrentState.SimulationTick >= TargetTickNine && client.CurrentStateHash == host.CurrentStateHash && hub.DelayedFrameCount == ZeroCount) { break; }

        if(host.CurrentState.SimulationTick >= TargetTickNine) { continue; }

        if(host.CurrentStateHash != client.CurrentStateHash || hub.DelayedFrameCount > ZeroCount) { continue; }

        if(host.IsActivePlayerAi)
        {
          if(client.TickAi(FrameDeltaSeconds)) { clientDispatchedAi = true; }

          if(host.TickAi(FrameDeltaSeconds , out PlaceTileCommand aiCmd , out _))
          {
            Assert.That(aiCmd.PlayerId , Is.EqualTo(ProximityGameState.Player3Id));
            aiMovesDispatched += OneStep;
          }
        }
        else if(host.CurrentState.ActivePlayerId == host.LocalPlayerId) { Assert.That(host.TrySubmitLocalMove(FindFirstEmptyCell(host.CurrentState) , out _) , Is.True); }
        else if(client.CurrentState.ActivePlayerId == client.LocalPlayerId) { Assert.That(client.TrySubmitLocalMove(FindFirstEmptyCell(client.CurrentState) , out _) , Is.True); }
      }

      yield return PumpRelayFrames(hub , host , client);

      Assert.That(clientDispatchedAi , Is.False);
      Assert.That(aiMovesDispatched , Is.EqualTo((int)(TargetTickNine / ThreePlayers)));
      Assert.That(host.CurrentState.SimulationTick , Is.EqualTo(TargetTickNine));
      Assert.That(client.CurrentState.SimulationTick , Is.EqualTo(TargetTickNine));
      Assert.That(client.CurrentStateHash , Is.EqualTo(host.CurrentStateHash));
      Assert.That(host.Metrics.DesyncCount , Is.EqualTo(ExpectedZeroCount));
      Assert.That(client.Metrics.DesyncCount , Is.EqualTo(ExpectedZeroCount));
    }

    [UnityTest]
    public IEnumerator MixedOnlineMatch_FourPlayerRandomTurnsWithDesyncRecovery_ConvergesAcrossUnityFrames()
    {
      InMemoryPlayModeRelayHub hub = new(LatencyTwoFrames);
      using FakePlayModeWebSocketClient ws1 = hub.CreateClient();
      using FakePlayModeWebSocketClient ws2 = hub.CreateClient();

      MatchRulesConfig rules = MatchRulesConfig.Create(randomTurns : true , enableHoles : true , EightHoles , EightHoles);
      CreateMixedOnlineTwoHumanMatch(ws1 , ws2 , FourPlayers , rules , out ProximityPeerSession host , out ProximityPeerSession client);

      yield return PumpRelayFrames(hub , host , client);

      // Phase 1: Advance to Tick 6 under random turns with 2 Humans + 2 AI
      yield return AdvanceMixedOnlineToTick(hub , host , client , TargetTickMidMatch);

      Assert.That(host.CurrentState.SimulationTick , Is.EqualTo(TargetTickMidMatch));
      Assert.That(client.CurrentStateHash , Is.EqualTo(host.CurrentStateHash));

      // Phase 2: Force hash divergence on Client P2 and verify authoritative snapshot recovery
      ProximityPeerSession divergedSource = new(new());
      divergedSource.StartOfflineMatch(CorruptedSeed , FourPlayers);
      for(int turn = StartFrame ; turn < (int)TargetTickMidMatch ; turn++) { divergedSource.TrySubmitLocalMove(FindFirstEmptyCell(divergedSource.CurrentState) , out _); }

      ProximityGameState divergedState = divergedSource.CurrentState;
      client.Reconciler.ApplyAuthoritativeSnapshot(in divergedState);
      Assert.That(client.CurrentStateHash , Is.Not.EqualTo(host.CurrentStateHash));

      Assert.That(client.TryBroadcastStateHashDigest(TransportDeliveryMode.Reliable) , Is.True);
      yield return PumpRelayFrames(hub , host , client);

      Assert.That(host.Metrics.DesyncCount , Is.GreaterThanOrEqualTo(ExpectedOneCount));
      Assert.That(host.Metrics.SnapshotsSent , Is.GreaterThanOrEqualTo(ExpectedOneCount));
      Assert.That(client.Metrics.SnapshotsApplied , Is.GreaterThanOrEqualTo(ExpectedOneCount));
      Assert.That(client.CurrentStateHash , Is.EqualTo(host.CurrentStateHash));

      // Phase 3: Continue mixed human/AI play to Tick 12 in full parity
      yield return AdvanceMixedOnlineToTick(hub , host , client , TargetTickTwelve);

      Assert.That(host.CurrentState.SimulationTick , Is.EqualTo(TargetTickTwelve));
      Assert.That(client.CurrentState.SimulationTick , Is.EqualTo(TargetTickTwelve));
      Assert.That(client.CurrentStateHash , Is.EqualTo(host.CurrentStateHash));
    }

    private static IEnumerator AdvanceMixedOnlineToTick(InMemoryPlayModeRelayHub hub , ProximityPeerSession host , ProximityPeerSession client , uint targetTick)
    {
      for(int frame = StartFrame ; frame < MaxOnlineWaitFrames ; frame++)
      {
        yield return null;
        hub.AdvanceFrame();
        host.Poll();
        client.Poll();

        if(host.CurrentState.SimulationTick >= targetTick && client.CurrentStateHash == host.CurrentStateHash && hub.DelayedFrameCount == ZeroCount) { yield break; }

        if(host.CurrentState.SimulationTick >= targetTick) { continue; }

        if(host.CurrentStateHash != client.CurrentStateHash || hub.DelayedFrameCount > ZeroCount) { continue; }

        if(host.IsActivePlayerAi) { host.TickAi(FrameDeltaSeconds); }
        else if(host.CurrentState.ActivePlayerId == host.LocalPlayerId) { host.TrySubmitLocalMove(FindFirstEmptyCell(host.CurrentState) , out _); }
        else if(client.CurrentState.ActivePlayerId == client.LocalPlayerId) { client.TrySubmitLocalMove(FindFirstEmptyCell(client.CurrentState) , out _); }
      }

      yield return PumpRelayFrames(hub , host , client);
    }

    private static IEnumerator PumpRelayFrames(InMemoryPlayModeRelayHub hub , ProximityPeerSession host , ProximityPeerSession client)
    {
      for(int frame = StartFrame ; frame < MaxOnlineWaitFrames ; frame++)
      {
        yield return null;
        hub.AdvanceFrame();
        int processed = host.Poll() + client.Poll();
        if(hub.DelayedFrameCount == ZeroCount && processed == ZeroCount) { break; }
      }
    }

    private static void CreateMixedOnlineTwoHumanMatch(FakePlayModeWebSocketClient ws1 , FakePlayModeWebSocketClient ws2 , byte playerCount , MatchRulesConfig rules , out ProximityPeerSession host , out ProximityPeerSession client)
    {
      RoomLobbyClient l1 = new(ws1);
      RoomLobbyClient l2 = new(ws2);

      l1.TryConnectAndJoin(RelayBaseUrl , RoomCode.AsSpan() , playerCount);
      l2.TryConnectAndJoin(RelayBaseUrl , RoomCode.AsSpan() , playerCount);
      l1.Poll();
      l2.Poll();
      l1.Poll();
      l2.Poll();

      l1.TrySetReady(true);
      l2.TrySetReady(true);
      l1.Poll();
      l2.Poll();

      byte budget = playerCount == FourPlayers ? TileBudgetFourPlayers : TileBudgetThreePlayers;
      l1.TryDispatchMatchHandshake(MatchSeed , budget , requireAllReady : true , out _ , rules , fillEmptySeatsWithAi : true);
      l1.Poll();
      l2.Poll();

      l1.TryCreateMatchTransport(out WebSocketNetworkTransport t1);
      l2.TryCreateMatchTransport(out WebSocketNetworkTransport t2);

      MatchHandshakePacket hs = l1.ReceivedMatchHandshake;
      host = new(new() , t1 , hs.HostPlayerId , DigestIntervalOneTick , AiTurnDelaySeconds);
      client = new(new() , t2 , hs.HostPlayerId , DigestIntervalOneTick , ZeroDelaySeconds);

      host.StartHostMatch(hs.MatchSeed , hs.PlayerCount , hs.TileBudget , rules , hs.AiSeatMask);
      client.Poll();
    }

    private static byte FindFirstEmptyCell(in ProximityGameState state)
    {
      for(int cell = StartFrame ; cell < ProximityGameState.TotalCells ; cell++)
      {
        if(state.Owners[cell] == ProximityGameState.EmptyOwner) { return (byte)cell; }
      }

      return InvalidCell;
    }

    private static int CountCellsWithOwner(in ProximityGameState state , byte ownerId)
    {
      int count = ZeroCount;
      for(int cell = StartFrame ; cell < ProximityGameState.TotalCells ; cell++)
      {
        if(state.Owners[cell] == ownerId) { count += OneStep; }
      }

      return count;
    }
  }
}