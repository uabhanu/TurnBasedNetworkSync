namespace Tests.Editor.AI
{
  using Lobby;
  using NUnit.Framework;
  using Runtime.AI;
  using Runtime.Commands;
  using Runtime.Lobby;
  using Runtime.Simulation;
  using Runtime.State;
  using Runtime.Transport;
  using System;

  [TestFixture]
  public sealed class AiMatchIntegrationTests
  {
    private const uint CommandIdFour = 4u;
    private const uint CommandIdOne = 1u;
    private const uint CommandIdThree = 3u;
    private const uint CommandIdTwo = 2u;
    private const uint CorruptedSeed = 99441u;
    private const uint DigestIntervalOneTick = 1u;
    private const byte EightHoles = 8;
    private const uint ExpectedOneCount = 1u;
    private const int ExpectedOneToTwentySum = 210;
    private const uint ExpectedTickThree = 3u;
    private const int ExpectedTwentyTurns = 20;
    private const uint ExpectedZeroCount = 0u;
    private const byte FourPlayers = 4;
    private const float FullAiDelayStepSeconds = 0.2f;
    private const byte InvalidCell = byte.MaxValue;
    private const uint MatchSeed = 77319u;
    private const int MaxMatchLoopIterations = 128;
    private const int OneStep = 1;
    private const int PlayerArraySize = ProximityGameState.MaxPlayerCount + 1;
    private const string RelayBaseUrl = "wss://proximity-room-relay.workers.dev";
    private const string RoomCode = "D5R9W3";
    private const byte SixteenHoles = 16;
    private const int StartIndex = 0;
    private const byte ThreePlayers = 3;
    private const uint TickZero = 0u;
    private const byte TwoPlayers = 2;
    private const long ZeroAllocatedBytes = 0L;
    private const int ZeroCount = 0;
    private const float ZeroDelaySeconds = 0.0f;

    [TestCase(TwoPlayers)]
    [TestCase(ThreePlayers)]
    [TestCase(FourPlayers)]
    public void SinglePlayerFullMatch_WithHolesAndBalancedDecks_CompletesFairlyWithZeroHeapAllocations(byte playerCount)
    {
      WarmUpSinglePlayerFullMatch(playerCount);

      var rules = MatchRulesConfig.Create(false , true , EightHoles , EightHoles);
      ProximityPeerSession session = new(new ProximityRollbackReconciler() , aiTurnDelaySeconds : ZeroDelaySeconds);
      session.StartSinglePlayerMatch(MatchSeed , playerCount , ProximityGameState.UnlimitedTileBudget , rules);

      var turnsPerPlayer = new int[PlayerArraySize];
      var tileSumPerPlayer = new int[PlayerArraySize];

      long allocatedBefore = GC.GetAllocatedBytesForCurrentThread();

      bool completedCleanly = RunSinglePlayerMatchToCompletion(session , turnsPerPlayer , tileSumPerPlayer);

      long allocatedBytes = GC.GetAllocatedBytesForCurrentThread() - allocatedBefore;

      ProximityGameState finalState = session.CurrentState;
      int expectedTilesPerPlayer = (ProximityGameState.TotalCells - EightHoles) / playerCount;
      int expectedTotalTicks = expectedTilesPerPlayer * playerCount;
      int preservedHoleCount = CountCellsWithOwner(in finalState , ProximityGameState.HoleOwner);

      Assert.That(allocatedBytes , Is.EqualTo(ZeroAllocatedBytes));
      Assert.That(completedCleanly , Is.True);
      Assert.That(finalState.MatchPhase , Is.EqualTo(MatchPhase.Completed));
      Assert.That(finalState.SimulationTick , Is.EqualTo((uint)expectedTotalTicks));
      Assert.That(preservedHoleCount , Is.EqualTo(EightHoles));

      int expectedTileSum = tileSumPerPlayer[ProximityGameState.Player1Id];
      for(byte seat = ProximityGameState.Player1Id ; seat <= playerCount ; seat++)
      {
        Assert.That(turnsPerPlayer[seat] , Is.EqualTo(expectedTilesPerPlayer));
        Assert.That(tileSumPerPlayer[seat] , Is.EqualTo(expectedTileSum));
      }
    }

    [Test]
    public void SinglePlayerFullMatch_FourPlayersWithRandomTurnsAndHoles_CompletesDeterministicallyAcrossTwoRuns_WithZeroHeapAllocations()
    {
      WarmUpSinglePlayerRandomTurnsMatch();

      var rules = MatchRulesConfig.Create(true , true , SixteenHoles , SixteenHoles);
      ProximityPeerSession runA = new(new ProximityRollbackReconciler() , aiTurnDelaySeconds : ZeroDelaySeconds);
      ProximityPeerSession runB = new(new ProximityRollbackReconciler() , aiTurnDelaySeconds : ZeroDelaySeconds);
      runA.StartSinglePlayerMatch(MatchSeed , FourPlayers , ProximityGameState.UnlimitedTileBudget , rules);
      runB.StartSinglePlayerMatch(MatchSeed , FourPlayers , ProximityGameState.UnlimitedTileBudget , rules);

      var turnsA = new int[PlayerArraySize];
      var sumsA = new int[PlayerArraySize];
      var turnsB = new int[PlayerArraySize];
      var sumsB = new int[PlayerArraySize];

      long allocatedBefore = GC.GetAllocatedBytesForCurrentThread();

      bool completedA = RunSinglePlayerMatchToCompletion(runA , turnsA , sumsA);
      bool completedB = RunSinglePlayerMatchToCompletion(runB , turnsB , sumsB);

      long allocatedBytes = GC.GetAllocatedBytesForCurrentThread() - allocatedBefore;

      Assert.That(allocatedBytes , Is.EqualTo(ZeroAllocatedBytes));
      Assert.That(completedA && completedB , Is.True);
      Assert.That(runA.CurrentState.MatchPhase , Is.EqualTo(MatchPhase.Completed));
      Assert.That(runB.CurrentStateHash , Is.EqualTo(runA.CurrentStateHash));
      Assert.That(CountCellsWithOwner(runA.CurrentState , ProximityGameState.HoleOwner) , Is.EqualTo(SixteenHoles));

      for(byte seat = ProximityGameState.Player1Id ; seat <= FourPlayers ; seat++)
      {
        Assert.That(turnsA[seat] , Is.EqualTo(ExpectedTwentyTurns));
        Assert.That(sumsA[seat] , Is.EqualTo(ExpectedOneToTwentySum));
        Assert.That(turnsB[seat] , Is.EqualTo(ExpectedTwentyTurns));
        Assert.That(sumsB[seat] , Is.EqualTo(ExpectedOneToTwentySum));
      }
    }

    [TestCase(ThreePlayers)]
    [TestCase(FourPlayers)]
    public void OnlineMixedHumanAiFullMatch_TwoHumansPlusBots_ConvergesIdenticalFinalHashWithZeroDesyncsAndZeroHeapAllocations(byte playerCount)
    {
      WarmUpMixedOnlineFullMatch(playerCount);

      InMemoryRoomRelayHub hub = new();
      using FakeRoomWebSocketClient ws1 = hub.CreateClient();
      using FakeRoomWebSocketClient ws2 = hub.CreateClient();

      var rules = MatchRulesConfig.Create(true , true , EightHoles , EightHoles);
      SetupTwoHumanMixedOnlineMatch(ws1 , ws2 , playerCount , rules , out ProximityPeerSession host , out ProximityPeerSession client);

      var turnsPerPlayer = new int[PlayerArraySize];
      var tileSumPerPlayer = new int[PlayerArraySize];

      long allocatedBefore = GC.GetAllocatedBytesForCurrentThread();

      bool completedCleanly = RunOnlineMixedMatchToCompletion(host , client , turnsPerPlayer , tileSumPerPlayer , out bool clientEverDispatchedAi);

      long allocatedBytes = GC.GetAllocatedBytesForCurrentThread() - allocatedBefore;

      ProximityGameState finalHostState = host.CurrentState;
      int expectedTilesPerPlayer = (ProximityGameState.TotalCells - EightHoles) / playerCount;
      int expectedTotalTicks = expectedTilesPerPlayer * playerCount;

      Assert.That(allocatedBytes , Is.EqualTo(ZeroAllocatedBytes));
      Assert.That(completedCleanly , Is.True);
      Assert.That(clientEverDispatchedAi , Is.False);
      Assert.That(finalHostState.MatchPhase , Is.EqualTo(MatchPhase.Completed));
      Assert.That(client.CurrentState.MatchPhase , Is.EqualTo(MatchPhase.Completed));
      Assert.That(finalHostState.SimulationTick , Is.EqualTo((uint)expectedTotalTicks));
      Assert.That(client.CurrentStateHash , Is.EqualTo(host.CurrentStateHash));
      Assert.That(host.Metrics.DesyncCount , Is.EqualTo(ExpectedZeroCount));
      Assert.That(client.Metrics.DesyncCount , Is.EqualTo(ExpectedZeroCount));

      int expectedSum = tileSumPerPlayer[ProximityGameState.Player1Id];
      for(byte seat = ProximityGameState.Player1Id ; seat <= playerCount ; seat++)
      {
        Assert.That(turnsPerPlayer[seat] , Is.EqualTo(expectedTilesPerPlayer));
        Assert.That(tileSumPerPlayer[seat] , Is.EqualTo(expectedSum));
      }
    }

    [Test]
    public void OnlineMixedHumanAiFullMatch_ThreeHumansAndOneAi_ConvergesAllThreeHumanPeersWithZeroDesyncsAndZeroHeapAllocations()
    {
      WarmUpThreeHumanOneAiFullMatch();

      InMemoryRoomRelayHub hub = new();
      using FakeRoomWebSocketClient ws1 = hub.CreateClient();
      using FakeRoomWebSocketClient ws2 = hub.CreateClient();
      using FakeRoomWebSocketClient ws3 = hub.CreateClient();

      var rules = MatchRulesConfig.Create(true , true , EightHoles , EightHoles);
      SetupThreeHumanOneAiOnlineMatch(ws1 , ws2 , ws3 , rules , out ProximityPeerSession host , out ProximityPeerSession client2 , out ProximityPeerSession client3);

      var turnsPerPlayer = new int[PlayerArraySize];
      var tileSumPerPlayer = new int[PlayerArraySize];

      long allocatedBefore = GC.GetAllocatedBytesForCurrentThread();

      bool completedCleanly = RunOnlineThreeHumanOneAiMatchToCompletion(host , client2 , client3 , turnsPerPlayer , tileSumPerPlayer , out bool anyClientDispatchedAi);

      long allocatedBytes = GC.GetAllocatedBytesForCurrentThread() - allocatedBefore;

      ProximityGameState finalHostState = host.CurrentState;
      int expectedTilesPerPlayer = (ProximityGameState.TotalCells - EightHoles) / FourPlayers;
      int expectedTotalTicks = expectedTilesPerPlayer * FourPlayers;
      byte expectedAiMask = SeatMaskUtility.CreateSeatBit(ProximityGameState.Player4Id);

      Assert.That(allocatedBytes , Is.EqualTo(ZeroAllocatedBytes));
      Assert.That(completedCleanly , Is.True);
      Assert.That(anyClientDispatchedAi , Is.False);
      Assert.That(host.AiSeatMask , Is.EqualTo(expectedAiMask));
      Assert.That(client2.AiSeatMask , Is.EqualTo(expectedAiMask));
      Assert.That(client3.AiSeatMask , Is.EqualTo(expectedAiMask));
      Assert.That(finalHostState.MatchPhase , Is.EqualTo(MatchPhase.Completed));
      Assert.That(client2.CurrentState.MatchPhase , Is.EqualTo(MatchPhase.Completed));
      Assert.That(client3.CurrentState.MatchPhase , Is.EqualTo(MatchPhase.Completed));
      Assert.That(finalHostState.SimulationTick , Is.EqualTo((uint)expectedTotalTicks));
      Assert.That(client2.CurrentStateHash , Is.EqualTo(host.CurrentStateHash));
      Assert.That(client3.CurrentStateHash , Is.EqualTo(host.CurrentStateHash));
      Assert.That(host.Metrics.DesyncCount , Is.EqualTo(ExpectedZeroCount));
      Assert.That(client2.Metrics.DesyncCount , Is.EqualTo(ExpectedZeroCount));
      Assert.That(client3.Metrics.DesyncCount , Is.EqualTo(ExpectedZeroCount));

      int expectedSum = tileSumPerPlayer[ProximityGameState.Player1Id];
      for(byte seat = ProximityGameState.Player1Id ; seat <= FourPlayers ; seat++)
      {
        Assert.That(turnsPerPlayer[seat] , Is.EqualTo(expectedTilesPerPlayer));
        Assert.That(tileSumPerPlayer[seat] , Is.EqualTo(expectedSum));
      }
    }

    [Test]
    public void MixedHumanAi_LateCommandRollback_ConvergesIdenticalStateHashAndNextAiMove_WithZeroHeapAllocations()
    {
      WarmUpRollbackParityHotPaths();

      var rules = MatchRulesConfig.Create(false , true , EightHoles , EightHoles);
      ProximityRollbackReconciler rollbackReconciler = new();
      ProximityRollbackReconciler canonicalReconciler = new();
      rollbackReconciler.Initialise(MatchSeed , ThreePlayers , ProximityGameState.UnlimitedTileBudget , rules);
      canonicalReconciler.Initialise(MatchSeed , ThreePlayers , ProximityGameState.UnlimitedTileBudget , rules);

      ProximityGameState initialState = rollbackReconciler.CurrentState;
      byte p1Tick0Tile = initialState.NextTileValue;
      byte firstEmptyCell = FindFirstEmptyCell(in initialState);

      long allocatedBefore = GC.GetAllocatedBytesForCurrentThread();

      // 1. Run P1 original move (Id 2) + AI P2 (Id 3) + AI P3 (Id 4)
      PlaceTileCommand cmd0Original = new() { CommandId = CommandIdTwo , TargetTick = TickZero , PlayerId = ProximityGameState.Player1Id , CellIndex = firstEmptyCell , TileValue = p1Tick0Tile };
      bool acceptedOriginal = rollbackReconciler.TrySubmitCommand(in cmd0Original , out _);

      ProximityGameState stateAfterP1 = rollbackReconciler.CurrentState;
      bool builtAiP2 = ProximityBotEvaluator.TryBuildMoveCommand(in stateAfterP1 , CommandIdThree , out PlaceTileCommand cmd1Ai);
      bool acceptedAiP2 = rollbackReconciler.TrySubmitCommand(in cmd1Ai , out _);

      ProximityGameState stateAfterP2 = rollbackReconciler.CurrentState;
      bool builtAiP3 = ProximityBotEvaluator.TryBuildMoveCommand(in stateAfterP2 , CommandIdFour , out PlaceTileCommand cmd2Ai);
      bool acceptedAiP3 = rollbackReconciler.TrySubmitCommand(in cmd2Ai , out _);

      // 2. Late earlier-ID command arrives at Tick 0 on a cell unused by original or AI moves
      byte alternateCell = FindEmptyCellExcluding(in initialState , firstEmptyCell , cmd1Ai.CellIndex , cmd2Ai.CellIndex);
      PlaceTileCommand cmd0Late = new() { CommandId = CommandIdOne , TargetTick = TickZero , PlayerId = ProximityGameState.Player1Id , CellIndex = alternateCell , TileValue = p1Tick0Tile };
      bool acceptedLate = rollbackReconciler.TrySubmitCommand(in cmd0Late , out bool didRollback);

      // 3. Replay canonical in-order timeline on fresh reconciler (zero rollbacks)
      bool canon0 = canonicalReconciler.TrySubmitCommand(in cmd0Late , out bool canonRb0);
      bool canon1 = canonicalReconciler.TrySubmitCommand(in cmd1Ai , out bool canonRb1);
      bool canon2 = canonicalReconciler.TrySubmitCommand(in cmd2Ai , out bool canonRb2);

      // 4. Verify next bot evaluation is identical after rollback convergence
      ProximityGameState convergedRollbackState = rollbackReconciler.CurrentState;
      ProximityGameState convergedCanonicalState = canonicalReconciler.CurrentState;
      bool nextMoveRollbackOk = ProximityBotEvaluator.TrySelectBestMove(in convergedRollbackState , out byte nextCellRollback);
      bool nextMoveCanonicalOk = ProximityBotEvaluator.TrySelectBestMove(in convergedCanonicalState , out byte nextCellCanonical);

      long allocatedBytes = GC.GetAllocatedBytesForCurrentThread() - allocatedBefore;

      Assert.That(allocatedBytes , Is.EqualTo(ZeroAllocatedBytes));
      Assert.That(acceptedOriginal && builtAiP2 && acceptedAiP2 && builtAiP3 && acceptedAiP3 && acceptedLate , Is.True);
      Assert.That(didRollback , Is.True);
      Assert.That(canon0 && canon1 && canon2 , Is.True);
      Assert.That(canonRb0 || canonRb1 || canonRb2 , Is.False);
      Assert.That(rollbackReconciler.CurrentState.SimulationTick , Is.EqualTo(ExpectedTickThree));
      Assert.That(rollbackReconciler.CurrentStateHash , Is.EqualTo(canonicalReconciler.CurrentStateHash));
      Assert.That(rollbackReconciler.CurrentState.Owners[alternateCell] , Is.EqualTo(canonicalReconciler.CurrentState.Owners[alternateCell]));
      Assert.That(rollbackReconciler.CurrentState.Owners[alternateCell] , Is.Not.EqualTo(ProximityGameState.EmptyOwner));
      Assert.That(rollbackReconciler.CurrentState.Owners[firstEmptyCell] , Is.EqualTo(ProximityGameState.EmptyOwner));
      Assert.That(nextMoveRollbackOk && nextMoveCanonicalOk , Is.True);
      Assert.That(nextCellRollback , Is.EqualTo(nextCellCanonical));
    }

    [Test]
    public void OnlineMixedHumanAi_MidMatchClientDesyncAfterAiTurn_RestoresAuthoritativeSnapshotAndContinuesInSync()
    {
      InMemoryRoomRelayHub hub = new();
      using FakeRoomWebSocketClient ws1 = hub.CreateClient();
      using FakeRoomWebSocketClient ws2 = hub.CreateClient();

      var rules = MatchRulesConfig.Create(false , true , EightHoles , EightHoles);
      SetupTwoHumanMixedOnlineMatch(ws1 , ws2 , ThreePlayers , rules , out ProximityPeerSession host , out ProximityPeerSession client);

      // Round 1: Human P1 -> Human P2 -> AI P3
      Assert.That(host.TrySubmitLocalMove(FindFirstEmptyCell(host.CurrentState) , out _) , Is.True);
      PollBoth(host , client);

      Assert.That(client.TrySubmitLocalMove(FindFirstEmptyCell(client.CurrentState) , out _) , Is.True);
      PollBoth(host , client);

      Assert.That(host.TickAi(FullAiDelayStepSeconds , out PlaceTileCommand aiCmd1 , out _) , Is.True);
      Assert.That(aiCmd1.PlayerId , Is.EqualTo(ProximityGameState.Player3Id));
      PollBoth(host , client);

      Assert.That(host.CurrentState.SimulationTick , Is.EqualTo(ExpectedTickThree));
      Assert.That(client.CurrentStateHash , Is.EqualTo(host.CurrentStateHash));

      // Corrupt Client P2 state at Tick 3
      ProximityPeerSession corruptedSource = new(new ProximityRollbackReconciler());
      corruptedSource.StartOfflineMatch(CorruptedSeed , ThreePlayers);
      for(int turn = StartIndex ; turn < (int)ExpectedTickThree ; turn++) corruptedSource.TrySubmitLocalMove(FindFirstEmptyCell(corruptedSource.CurrentState) , out _);

      ProximityGameState corruptedState = corruptedSource.CurrentState;
      client.Reconciler.ApplyAuthoritativeSnapshot(in corruptedState);
      Assert.That(client.CurrentStateHash , Is.Not.EqualTo(host.CurrentStateHash));

      // Client sends digest -> Host detects desync and pushes authoritative snapshot
      Assert.That(client.TryBroadcastStateHashDigest(TransportDeliveryMode.Reliable) , Is.True);
      PollBoth(host , client);
      PollBoth(host , client);

      Assert.That(host.Metrics.DesyncCount , Is.GreaterThanOrEqualTo(ExpectedOneCount));
      Assert.That(host.Metrics.SnapshotsSent , Is.GreaterThanOrEqualTo(ExpectedOneCount));
      Assert.That(client.Metrics.SnapshotsApplied , Is.GreaterThanOrEqualTo(ExpectedOneCount));
      Assert.That(client.CurrentStateHash , Is.EqualTo(host.CurrentStateHash));
      Assert.That(client.IsAiSeat(ProximityGameState.Player3Id) , Is.True);

      // Round 2 continues smoothly across both humans and AI Seat 3
      Assert.That(host.TrySubmitLocalMove(FindFirstEmptyCell(host.CurrentState) , out _) , Is.True);
      PollBoth(host , client);

      Assert.That(client.TrySubmitLocalMove(FindFirstEmptyCell(client.CurrentState) , out _) , Is.True);
      PollBoth(host , client);

      Assert.That(host.TickAi(FullAiDelayStepSeconds , out PlaceTileCommand aiCmd2 , out _) , Is.True);
      Assert.That(aiCmd2.PlayerId , Is.EqualTo(ProximityGameState.Player3Id));
      PollBoth(host , client);

      Assert.That(client.CurrentStateHash , Is.EqualTo(host.CurrentStateHash));
    }

    private static bool RunSinglePlayerMatchToCompletion(ProximityPeerSession session , int[] turnsPerPlayer , int[] tileSumPerPlayer)
    {
      for(int step = StartIndex ; step < MaxMatchLoopIterations ; step++)
      {
        ProximityGameState state = session.CurrentState;
        if(state.MatchPhase == MatchPhase.Completed) return true;

        if(session.IsActivePlayerAi)
        {
          if(!session.TickAi(FullAiDelayStepSeconds , out PlaceTileCommand aiCmd , out _)) return false;

          turnsPerPlayer[aiCmd.PlayerId] += OneStep;
          tileSumPerPlayer[aiCmd.PlayerId] += aiCmd.TileValue;
        }
        else
        {
          byte cell = FindFirstEmptyCell(in state);
          if(cell == InvalidCell) return false;

          byte activePlayer = state.ActivePlayerId;
          byte tileValue = state.NextTileValue;
          if(!session.TrySubmitLocalMove(cell , out _)) return false;

          turnsPerPlayer[activePlayer] += OneStep;
          tileSumPerPlayer[activePlayer] += tileValue;
        }
      }

      return session.CurrentState.MatchPhase == MatchPhase.Completed;
    }

    private static bool RunOnlineMixedMatchToCompletion(ProximityPeerSession host , ProximityPeerSession client , int[] turnsPerPlayer , int[] tileSumPerPlayer , out bool clientEverDispatchedAi)
    {
      clientEverDispatchedAi = false;

      for(int step = StartIndex ; step < MaxMatchLoopIterations ; step++)
      {
        ProximityGameState hostState = host.CurrentState;
        if(hostState.MatchPhase == MatchPhase.Completed) return true;

        if(host.IsActivePlayerAi)
        {
          if(client.TickAi(FullAiDelayStepSeconds)) clientEverDispatchedAi = true;

          if(!host.TickAi(FullAiDelayStepSeconds , out PlaceTileCommand aiCmd , out _)) return false;

          turnsPerPlayer[aiCmd.PlayerId] += OneStep;
          tileSumPerPlayer[aiCmd.PlayerId] += aiCmd.TileValue;
        }
        else if(hostState.ActivePlayerId == host.LocalPlayerId)
        {
          byte cell = FindFirstEmptyCell(in hostState);
          if(cell == InvalidCell) return false;

          byte tileValue = hostState.NextTileValue;
          if(!host.TrySubmitLocalMove(cell , out _)) return false;

          turnsPerPlayer[host.LocalPlayerId] += OneStep;
          tileSumPerPlayer[host.LocalPlayerId] += tileValue;
        }
        else
        {
          ProximityGameState clientState = client.CurrentState;
          byte cell = FindFirstEmptyCell(in clientState);
          if(cell == InvalidCell) return false;

          byte tileValue = clientState.NextTileValue;
          if(!client.TrySubmitLocalMove(cell , out _)) return false;

          turnsPerPlayer[client.LocalPlayerId] += OneStep;
          tileSumPerPlayer[client.LocalPlayerId] += tileValue;
        }

        PollBoth(host , client);
      }

      return host.CurrentState.MatchPhase == MatchPhase.Completed;
    }

    private static bool RunOnlineThreeHumanOneAiMatchToCompletion(ProximityPeerSession host , ProximityPeerSession client2 , ProximityPeerSession client3 , int[] turnsPerPlayer , int[] tileSumPerPlayer , out bool anyClientDispatchedAi)
    {
      anyClientDispatchedAi = false;

      for(int step = StartIndex ; step < MaxMatchLoopIterations ; step++)
      {
        ProximityGameState hostState = host.CurrentState;
        if(hostState.MatchPhase == MatchPhase.Completed) return true;

        if(host.IsActivePlayerAi)
        {
          if(client2.TickAi(FullAiDelayStepSeconds) || client3.TickAi(FullAiDelayStepSeconds)) anyClientDispatchedAi = true;

          if(!host.TickAi(FullAiDelayStepSeconds , out PlaceTileCommand aiCmd , out _)) return false;

          turnsPerPlayer[aiCmd.PlayerId] += OneStep;
          tileSumPerPlayer[aiCmd.PlayerId] += aiCmd.TileValue;
        }
        else if(hostState.ActivePlayerId == host.LocalPlayerId)
        {
          byte cell = FindFirstEmptyCell(in hostState);
          if(cell == InvalidCell) return false;

          byte tileValue = hostState.NextTileValue;
          if(!host.TrySubmitLocalMove(cell , out _)) return false;

          turnsPerPlayer[host.LocalPlayerId] += OneStep;
          tileSumPerPlayer[host.LocalPlayerId] += tileValue;
        }
        else if(hostState.ActivePlayerId == client2.LocalPlayerId)
        {
          ProximityGameState clientState = client2.CurrentState;
          byte cell = FindFirstEmptyCell(in clientState);
          if(cell == InvalidCell) return false;

          byte tileValue = clientState.NextTileValue;
          if(!client2.TrySubmitLocalMove(cell , out _)) return false;

          turnsPerPlayer[client2.LocalPlayerId] += OneStep;
          tileSumPerPlayer[client2.LocalPlayerId] += tileValue;
        }
        else
        {
          ProximityGameState clientState = client3.CurrentState;
          byte cell = FindFirstEmptyCell(in clientState);
          if(cell == InvalidCell) return false;

          byte tileValue = clientState.NextTileValue;
          if(!client3.TrySubmitLocalMove(cell , out _)) return false;

          turnsPerPlayer[client3.LocalPlayerId] += OneStep;
          tileSumPerPlayer[client3.LocalPlayerId] += tileValue;
        }

        PollThree(host , client2 , client3);
      }

      return host.CurrentState.MatchPhase == MatchPhase.Completed;
    }

    private static void SetupTwoHumanMixedOnlineMatch(FakeRoomWebSocketClient ws1 , FakeRoomWebSocketClient ws2 , byte playerCount , MatchRulesConfig rules , out ProximityPeerSession host , out ProximityPeerSession client)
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

      byte fairBoardBudget = ComputeFairBoardBudget(playerCount , rules);
      l1.TryDispatchMatchHandshake(MatchSeed , fairBoardBudget , true , out _ , rules , true);
      l1.Poll();
      l2.Poll();

      l1.TryCreateMatchTransport(out WebSocketNetworkTransport t1);
      l2.TryCreateMatchTransport(out WebSocketNetworkTransport t2);

      MatchHandshakePacket hs = l1.ReceivedMatchHandshake;
      host = new ProximityPeerSession(new ProximityRollbackReconciler() , t1 , hs.HostPlayerId , DigestIntervalOneTick , ZeroDelaySeconds);
      client = new ProximityPeerSession(new ProximityRollbackReconciler() , t2 , hs.HostPlayerId , DigestIntervalOneTick , ZeroDelaySeconds);

      host.StartHostMatch(hs.MatchSeed , hs.PlayerCount , hs.TileBudget , rules , hs.AiSeatMask);
      client.Poll();
    }

    private static void SetupThreeHumanOneAiOnlineMatch(FakeRoomWebSocketClient ws1 , FakeRoomWebSocketClient ws2 , FakeRoomWebSocketClient ws3 , MatchRulesConfig rules , out ProximityPeerSession host , out ProximityPeerSession client2 , out ProximityPeerSession client3)
    {
      RoomLobbyClient l1 = new(ws1);
      RoomLobbyClient l2 = new(ws2);
      RoomLobbyClient l3 = new(ws3);

      l1.TryConnectAndJoin(RelayBaseUrl , RoomCode.AsSpan() , FourPlayers);
      l2.TryConnectAndJoin(RelayBaseUrl , RoomCode.AsSpan() , FourPlayers);
      l3.TryConnectAndJoin(RelayBaseUrl , RoomCode.AsSpan() , FourPlayers);
      PollLobbyThree(l1 , l2 , l3);
      PollLobbyThree(l1 , l2 , l3);

      l1.TrySetReady(true);
      l2.TrySetReady(true);
      l3.TrySetReady(true);
      PollLobbyThree(l1 , l2 , l3);

      byte fairBoardBudget = ComputeFairBoardBudget(FourPlayers , rules);
      l1.TryDispatchMatchHandshake(MatchSeed , fairBoardBudget , true , out _ , rules , true);
      PollLobbyThree(l1 , l2 , l3);

      l1.TryCreateMatchTransport(out WebSocketNetworkTransport t1);
      l2.TryCreateMatchTransport(out WebSocketNetworkTransport t2);
      l3.TryCreateMatchTransport(out WebSocketNetworkTransport t3);

      MatchHandshakePacket hs = l1.ReceivedMatchHandshake;
      host = new ProximityPeerSession(new ProximityRollbackReconciler() , t1 , hs.HostPlayerId , DigestIntervalOneTick , ZeroDelaySeconds);
      client2 = new ProximityPeerSession(new ProximityRollbackReconciler() , t2 , hs.HostPlayerId , DigestIntervalOneTick , ZeroDelaySeconds);
      client3 = new ProximityPeerSession(new ProximityRollbackReconciler() , t3 , hs.HostPlayerId , DigestIntervalOneTick , ZeroDelaySeconds);

      host.StartHostMatch(hs.MatchSeed , hs.PlayerCount , hs.TileBudget , rules , hs.AiSeatMask);
      client2.Poll();
      client3.Poll();
    }

    private static byte ComputeFairBoardBudget(byte playerCount , MatchRulesConfig rules)
    {
      int playableCells = ProximityGameState.TotalCells - rules.Sanitised().MaxHoleCount;
      return (byte)((playableCells / playerCount) * playerCount);
    }

    private static void PollLobbyThree(RoomLobbyClient l1 , RoomLobbyClient l2 , RoomLobbyClient l3)
    {
      l1.Poll();
      l2.Poll();
      l3.Poll();
    }

    private static void PollBoth(ProximityPeerSession host , ProximityPeerSession client)
    {
      host.Poll();
      client.Poll();
      host.Poll();
      client.Poll();
    }

    private static void PollThree(ProximityPeerSession host , ProximityPeerSession client2 , ProximityPeerSession client3)
    {
      host.Poll();
      client2.Poll();
      client3.Poll();
      host.Poll();
      client2.Poll();
      client3.Poll();
    }

    private static byte FindFirstEmptyCell(in ProximityGameState state)
    {
      for(int cell = StartIndex ; cell < ProximityGameState.TotalCells ; cell++)
        if(state.Owners[cell] == ProximityGameState.EmptyOwner)
          return (byte)cell;

      return InvalidCell;
    }

    private static byte FindEmptyCellExcluding(in ProximityGameState state , byte excludeA , byte excludeB , byte excludeC)
    {
      for(int cell = StartIndex ; cell < ProximityGameState.TotalCells ; cell++)
      {
        var candidate = (byte)cell;
        if(candidate == excludeA || candidate == excludeB || candidate == excludeC) continue;

        if(state.Owners[cell] == ProximityGameState.EmptyOwner) return candidate;
      }

      return InvalidCell;
    }

    private static int CountCellsWithOwner(in ProximityGameState state , byte ownerId)
    {
      int count = ZeroCount;
      for(int cell = StartIndex ; cell < ProximityGameState.TotalCells ; cell++)
        if(state.Owners[cell] == ownerId)
          count += OneStep;

      return count;
    }

    private static void WarmUpSinglePlayerFullMatch(byte playerCount)
    {
      var rules = MatchRulesConfig.Create(false , true , EightHoles , EightHoles);
      ProximityPeerSession session = new(new ProximityRollbackReconciler() , aiTurnDelaySeconds : ZeroDelaySeconds);
      session.StartSinglePlayerMatch(MatchSeed , playerCount , ProximityGameState.UnlimitedTileBudget , rules);
      RunSinglePlayerMatchToCompletion(session , new int[PlayerArraySize] , new int[PlayerArraySize]);
    }

    private static void WarmUpSinglePlayerRandomTurnsMatch()
    {
      var rules = MatchRulesConfig.Create(true , true , SixteenHoles , SixteenHoles);
      ProximityPeerSession session = new(new ProximityRollbackReconciler() , aiTurnDelaySeconds : ZeroDelaySeconds);
      session.StartSinglePlayerMatch(MatchSeed , FourPlayers , ProximityGameState.UnlimitedTileBudget , rules);
      RunSinglePlayerMatchToCompletion(session , new int[PlayerArraySize] , new int[PlayerArraySize]);
    }

    private static void WarmUpMixedOnlineFullMatch(byte playerCount)
    {
      InMemoryRoomRelayHub hub = new();
      using FakeRoomWebSocketClient ws1 = hub.CreateClient();
      using FakeRoomWebSocketClient ws2 = hub.CreateClient();

      var rules = MatchRulesConfig.Create(true , true , EightHoles , EightHoles);
      SetupTwoHumanMixedOnlineMatch(ws1 , ws2 , playerCount , rules , out ProximityPeerSession host , out ProximityPeerSession client);
      RunOnlineMixedMatchToCompletion(host , client , new int[PlayerArraySize] , new int[PlayerArraySize] , out _);
    }

    private static void WarmUpThreeHumanOneAiFullMatch()
    {
      InMemoryRoomRelayHub hub = new();
      using FakeRoomWebSocketClient ws1 = hub.CreateClient();
      using FakeRoomWebSocketClient ws2 = hub.CreateClient();
      using FakeRoomWebSocketClient ws3 = hub.CreateClient();

      var rules = MatchRulesConfig.Create(true , true , EightHoles , EightHoles);
      SetupThreeHumanOneAiOnlineMatch(ws1 , ws2 , ws3 , rules , out ProximityPeerSession host , out ProximityPeerSession client2 , out ProximityPeerSession client3);
      RunOnlineThreeHumanOneAiMatchToCompletion(host , client2 , client3 , new int[PlayerArraySize] , new int[PlayerArraySize] , out _);
    }

    private static void WarmUpRollbackParityHotPaths()
    {
      var rules = MatchRulesConfig.Create(false , true , EightHoles , EightHoles);
      ProximityRollbackReconciler reconciler = new();
      reconciler.Initialise(MatchSeed , ThreePlayers , ProximityGameState.UnlimitedTileBudget , rules);

      ProximityGameState initial = reconciler.CurrentState;
      byte cellA = FindFirstEmptyCell(in initial);
      PlaceTileCommand cmd0 = new() { CommandId = CommandIdTwo , TargetTick = TickZero , PlayerId = ProximityGameState.Player1Id , CellIndex = cellA , TileValue = initial.NextTileValue };
      reconciler.TrySubmitCommand(in cmd0 , out _);

      ProximityGameState afterP1 = reconciler.CurrentState;
      ProximityBotEvaluator.TryBuildMoveCommand(in afterP1 , CommandIdThree , out PlaceTileCommand cmd1);
      reconciler.TrySubmitCommand(in cmd1 , out _);

      byte cellB = FindEmptyCellExcluding(in initial , cellA , cmd1.CellIndex , InvalidCell);
      PlaceTileCommand late = new() { CommandId = CommandIdOne , TargetTick = TickZero , PlayerId = ProximityGameState.Player1Id , CellIndex = cellB , TileValue = initial.NextTileValue };
      reconciler.TrySubmitCommand(in late , out _);

      ProximityGameState converged = reconciler.CurrentState;
      _ = ProximityBotEvaluator.TrySelectBestMove(in converged , out _);
    }
  }
}