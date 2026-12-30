namespace Tests.Editor.Simulation
{
  using NUnit.Framework;
  using Runtime.Commands;
  using Runtime.Lobby;
  using Runtime.Presentation;
  using Runtime.Simulation;
  using Runtime.State;
  using Runtime.Transport;
  using System;
  using UnityEngine;
  using UnityEngine.UIElements;

  [TestFixture]
  public sealed class MatchRulesTests
  {
    private const byte AlternateSeedOffset = 37;
    private const byte CellIndexTwenty = 20;
    private const uint CommandIdStart = 1u;
    private const byte EightHoles = 8;
    private const byte ExpectedEightySevenTurns = 87;
    private const byte ExpectedThreePlayerTwentyNineTiles = 29;
    private const byte ExpectedTwentyOneZeroSum = 210;
    private const byte FourPlayers = 4;
    private const byte MaxHolesTwentyFour = 24;
    private const byte MinHolesEight = 8;
    private const byte NonMultipleMaxHoles = 20;
    private const byte NonMultipleMinHoles = 5;
    private const int OneStep = 1;
    private const byte SampleTileValue = 15;
    private const int SeedSweepCount = 16;
    private const byte SixteenHoles = 16;
    private const int StartIndex = 0;
    private const uint TestSeed = 424242u;
    private const byte ThreePlayers = 3;
    private const byte TwoPlayers = 2;
    private const byte UnassignedValue = 0;
    private const long ZeroAllocatedBytes = 0L;
    private const int ZeroCount = 0;
    private const int ZeroOffset = 0;

    private GameObject _boardHostObject;

    [TearDown]
    public void TearDown()
    {
      if(_boardHostObject != null)
      {
        UnityEngine.Object.DestroyImmediate(_boardHostObject);
        _boardHostObject = null;
      }
    }

    [TestCase(TwoPlayers)]
    [TestCase(ThreePlayers)]
    [TestCase(FourPlayers)]
    public void BalancedDecks_AllPlayerCounts_DeliverIdenticalTileSumAndIndependentShuffle_WithZeroHeapAllocations(byte playerCount)
    {
      WarmUpMatchRulesHotPaths();

      ProximityRollbackReconciler reconciler = new();

      long allocatedBefore = GC.GetAllocatedBytesForCurrentThread();
      reconciler.Initialise(TestSeed , playerCount);
      ProximityGameState state = reconciler.CurrentState;
      long allocatedBytes = GC.GetAllocatedBytesForCurrentThread() - allocatedBefore;

      Assert.That(allocatedBytes , Is.EqualTo(ZeroAllocatedBytes));
      Assert.That(state.HasBalancedDecks , Is.True);

      int expectedTilesPerPlayer = ProximityGameState.TotalCells / playerCount;
      Assert.That(state.TilesPerPlayer , Is.EqualTo((byte)expectedTilesPerPlayer));

      int baselineSum = ZeroCount;
      bool anyOrderDiffers = false;
      int[] p1Frequency = new int[ProximityGameState.MaxTileValue + OneStep];

      for(int cardIndex = StartIndex ; cardIndex < state.TilesPerPlayer ; cardIndex++)
      {
        byte tile = state.GetPlayerDeckTile(ProximityGameState.Player1Id , cardIndex);
        Assert.That(tile , Is.InRange(ProximityGameState.MinTileValue , ProximityGameState.MaxTileValue));
        baselineSum += tile;
        p1Frequency[tile]++;
      }

      // Every number 1..20 must appear at least once per full 20-tile set
      int minCopiesPerNumber = expectedTilesPerPlayer / ProximityGameState.MaxTileValue;
      for(int value = ProximityGameState.MinTileValue ; value <= ProximityGameState.MaxTileValue ; value++) { Assert.That(p1Frequency[value] , Is.GreaterThanOrEqualTo(minCopiesPerNumber)); }

      for(byte playerId = ProximityGameState.Player2Id ; playerId <= playerCount ; playerId++)
      {
        int playerSum = ZeroCount;
        int[] frequency = new int[ProximityGameState.MaxTileValue + OneStep];

        for(int cardIndex = StartIndex ; cardIndex < state.TilesPerPlayer ; cardIndex++)
        {
          byte tile = state.GetPlayerDeckTile(playerId , cardIndex);
          playerSum += tile;
          frequency[tile]++;

          if(tile != state.GetPlayerDeckTile(ProximityGameState.Player1Id , cardIndex)) { anyOrderDiffers = true; }
        }

        Assert.That(playerSum , Is.EqualTo(baselineSum));
        for(int value = ProximityGameState.MinTileValue ; value <= ProximityGameState.MaxTileValue ; value++) { Assert.That(frequency[value] , Is.EqualTo(p1Frequency[value])); }
      }

      Assert.That(anyOrderDiffers , Is.True);
    }

    [Test]
    public void BalancedDecks_FourPlayersWithSixteenHoles_YieldsExactOneToTwentySetSumPerPlayer()
    {
      MatchRulesConfig rules = MatchRulesConfig.Create(randomTurns : false , enableHoles : true , SixteenHoles , SixteenHoles);
      ProximityRollbackReconciler reconciler = new();
      reconciler.Initialise(TestSeed , FourPlayers , ProximityGameState.UnlimitedTileBudget , rules);

      ProximityGameState state = reconciler.CurrentState;
      Assert.That(state.HoleCount , Is.EqualTo(SixteenHoles));
      Assert.That(state.TilesPerPlayer , Is.EqualTo(ProximityGameState.MaxTileValue));

      for(byte playerId = ProximityGameState.Player1Id ; playerId <= FourPlayers ; playerId++)
      {
        int sum = ZeroCount;
        for(int cardIndex = StartIndex ; cardIndex < ProximityGameState.MaxTileValue ; cardIndex++) { sum += state.GetPlayerDeckTile(playerId , cardIndex); }

        Assert.That(sum , Is.EqualTo(ExpectedTwentyOneZeroSum));
      }
    }

    [Test]
    public void BoardHoles_MinMaxRange_AlwaysDivisibleByEightDeterministicAndExcludedFromMovesAndAdjacency_WithZeroHeapAllocations()
    {
      WarmUpMatchRulesHotPaths();

      // Verify non-multiple min/max snap cleanly to multiples of 8 (5 -> 8, 20 -> 16)
      MatchRulesConfig snapped = MatchRulesConfig.Create(randomTurns : false , enableHoles : true , NonMultipleMinHoles , NonMultipleMaxHoles);
      Assert.That(snapped.MinHoleCount , Is.EqualTo(EightHoles));
      Assert.That(snapped.MaxHoleCount , Is.EqualTo(SixteenHoles));

      MatchRulesConfig rangeRules = MatchRulesConfig.Create(randomTurns : false , enableHoles : true , MinHolesEight , MaxHolesTwentyFour);
      ProximityRollbackReconciler peerA = new();
      ProximityRollbackReconciler peerB = new();

      for(uint offset = StartIndex ; offset < SeedSweepCount ; offset++)
      {
        uint seed = TestSeed + (offset * AlternateSeedOffset);
        peerA.Initialise(seed , TwoPlayers , ProximityGameState.UnlimitedTileBudget , rangeRules);
        peerB.Initialise(seed , TwoPlayers , ProximityGameState.UnlimitedTileBudget , rangeRules);

        ProximityGameState stateA = peerA.CurrentState;
        Assert.That(stateA.HoleCount % MatchRulesConfig.HoleCountStep , Is.EqualTo(ZeroCount));
        Assert.That(stateA.HoleCount , Is.InRange(MinHolesEight , MaxHolesTwentyFour));
        Assert.That(peerA.CurrentStateHash , Is.EqualTo(peerB.CurrentStateHash));
      }

      // Verify blocked placement and adjacency exclusion at 0 B heap allocation
      MatchRulesConfig fixedHoles = MatchRulesConfig.Create(randomTurns : false , enableHoles : true , SixteenHoles , SixteenHoles);
      peerA.Initialise(TestSeed , TwoPlayers , ProximityGameState.UnlimitedTileBudget , fixedHoles);
      ProximityGameState state = peerA.CurrentState;

      byte holeCell = FindFirstCellByOwner(in state , ProximityGameState.HoleOwner);
      byte adjacentEmptyCell = FindEmptyCellAdjacentTo(in state , holeCell);

      PlaceTileCommand onHoleCommand = new() { CommandId = CommandIdStart , TargetTick = state.SimulationTick , PlayerId = state.ActivePlayerId , CellIndex = holeCell , TileValue = state.NextTileValue };

      PlaceTileCommand nextToHoleCommand = new() { CommandId = CommandIdStart + OneStep , TargetTick = state.SimulationTick , PlayerId = state.ActivePlayerId , CellIndex = adjacentEmptyCell , TileValue = state.NextTileValue };

      long allocatedBefore = GC.GetAllocatedBytesForCurrentThread();

      MoveValidationResult holeValidation = ProximityRuleset.ValidateMove(in state , in onHoleCommand);
      MoveValidationResult adjacentResult = nextToHoleCommand.Execute(ref state);

      long allocatedBytes = GC.GetAllocatedBytesForCurrentThread() - allocatedBefore;

      Assert.That(allocatedBytes , Is.EqualTo(ZeroAllocatedBytes));
      Assert.That(holeValidation , Is.EqualTo(MoveValidationResult.CellBlockedByHole));
      Assert.That(adjacentResult , Is.EqualTo(MoveValidationResult.Valid));
      Assert.That(state.Owners[holeCell] , Is.EqualTo(ProximityGameState.HoleOwner));
      Assert.That(state.Values[holeCell] , Is.EqualTo(ProximityGameState.NoTileValue));
      Assert.That(state.GetCaptures(ProximityGameState.Player1Id) , Is.EqualTo((ushort)ZeroCount));
      Assert.That(state.GetBuffUps(ProximityGameState.Player1Id) , Is.EqualTo((ushort)ZeroCount));
    }

    [Test]
    public void BoardHoles_ThreePlayersWithEightHoles_CompletesFairlyWithEqualTurnsAndTileSums()
    {
      MatchRulesConfig rules = MatchRulesConfig.Create(randomTurns : false , enableHoles : true , EightHoles , EightHoles);
      ProximityRollbackReconciler reconciler = new();
      reconciler.Initialise(TestSeed , ThreePlayers , ProximityGameState.UnlimitedTileBudget , rules);

      Assert.That(reconciler.CurrentState.HoleCount , Is.EqualTo(EightHoles));
      Assert.That(reconciler.CurrentState.TilesPerPlayer , Is.EqualTo(ExpectedThreePlayerTwentyNineTiles));

      int[] turnsTaken = new int[ThreePlayers + OneStep];
      int[] sumsReceived = new int[ThreePlayers + OneStep];
      uint commandId = CommandIdStart;

      for(byte cell = StartIndex ; cell < ProximityGameState.TotalCells ; cell++)
      {
        ProximityGameState current = reconciler.CurrentState;
        if(current.MatchPhase == MatchPhase.Completed) { break; }

        if(current.Owners[cell] != ProximityGameState.EmptyOwner) { continue; }

        byte actor = current.ActivePlayerId;
        byte tile = current.NextTileValue;
        PlaceTileCommand cmd = new() { CommandId = commandId++ , TargetTick = current.SimulationTick , PlayerId = actor , CellIndex = cell , TileValue = tile };

        Assert.That(reconciler.TrySubmitCommand(in cmd , out _) , Is.True);
        turnsTaken[actor]++;
        sumsReceived[actor] += tile;
      }

      ProximityGameState finalState = reconciler.CurrentState;
      Assert.That(finalState.MatchPhase , Is.EqualTo(MatchPhase.Completed));
      Assert.That(finalState.TilesPlaced , Is.EqualTo(ExpectedEightySevenTurns));
      Assert.That(turnsTaken[ProximityGameState.Player1Id] , Is.EqualTo(ExpectedThreePlayerTwentyNineTiles));
      Assert.That(turnsTaken[ProximityGameState.Player2Id] , Is.EqualTo(ExpectedThreePlayerTwentyNineTiles));
      Assert.That(turnsTaken[ProximityGameState.Player3Id] , Is.EqualTo(ExpectedThreePlayerTwentyNineTiles));
      Assert.That(sumsReceived[ProximityGameState.Player2Id] , Is.EqualTo(sumsReceived[ProximityGameState.Player1Id]));
      Assert.That(sumsReceived[ProximityGameState.Player3Id] , Is.EqualTo(sumsReceived[ProximityGameState.Player1Id]));
    }

    [Test]
    public void RandomTurns_PureRandomSelection_DeliversEqualTurnsEqualSumsAndRollbackParity_WithZeroHeapAllocations()
    {
      WarmUpMatchRulesHotPaths();

      MatchRulesConfig rules = MatchRulesConfig.Create(randomTurns : true , enableHoles : true , SixteenHoles , SixteenHoles);
      ProximityRollbackReconciler canonical = new();
      ProximityRollbackReconciler outOfOrder = new();
      canonical.Initialise(TestSeed , FourPlayers , ProximityGameState.UnlimitedTileBudget , rules);
      outOfOrder.Initialise(TestSeed , FourPlayers , ProximityGameState.UnlimitedTileBudget , rules);

      int[] turnsTaken = new int[FourPlayers + OneStep];
      int[] sumsReceived = new int[FourPlayers + OneStep];
      bool observedConsecutiveSamePlayer = false;
      byte previousPlayer = UnassignedValue;
      uint commandId = CommandIdStart;

      // Capture first two moves to verify out-of-order rollback under RandomTurns at 0 B
      ProximityGameState firstState = canonical.CurrentState;
      byte firstCell = FindFirstCellByOwner(in firstState , ProximityGameState.EmptyOwner);
      PlaceTileCommand firstMove = new() { CommandId = commandId++ , TargetTick = firstState.SimulationTick , PlayerId = firstState.ActivePlayerId , CellIndex = firstCell , TileValue = firstState.NextTileValue };

      canonical.TrySubmitCommand(in firstMove , out _);
      turnsTaken[firstMove.PlayerId]++;
      sumsReceived[firstMove.PlayerId] += firstMove.TileValue;
      previousPlayer = firstMove.PlayerId;

      ProximityGameState secondState = canonical.CurrentState;
      byte secondCell = FindFirstCellByOwner(in secondState , ProximityGameState.EmptyOwner);
      PlaceTileCommand secondMove = new() { CommandId = commandId++ , TargetTick = secondState.SimulationTick , PlayerId = secondState.ActivePlayerId , CellIndex = secondCell , TileValue = secondState.NextTileValue };

      canonical.TrySubmitCommand(in secondMove , out _);
      if(secondMove.PlayerId == previousPlayer) { observedConsecutiveSamePlayer = true; }

      turnsTaken[secondMove.PlayerId]++;
      sumsReceived[secondMove.PlayerId] += secondMove.TileValue;
      previousPlayer = secondMove.PlayerId;

      // Deliver secondMove before firstMove on outOfOrder peer and confirm rollback hash parity at 0 B
      long allocatedBefore = GC.GetAllocatedBytesForCurrentThread();
      outOfOrder.TrySubmitCommand(in secondMove , out _);
      outOfOrder.TrySubmitCommand(in firstMove , out _);
      ulong canonicalHash = canonical.CurrentStateHash;
      ulong replayedHash = outOfOrder.CurrentStateHash;
      long allocatedBytes = GC.GetAllocatedBytesForCurrentThread() - allocatedBefore;

      Assert.That(allocatedBytes , Is.EqualTo(ZeroAllocatedBytes));
      Assert.That(replayedHash , Is.EqualTo(canonicalHash));

      // Play out the rest of the match to verify every player finishes with 20 turns and exact 210 sum
      for(byte cell = StartIndex ; cell < ProximityGameState.TotalCells ; cell++)
      {
        ProximityGameState current = canonical.CurrentState;
        if(current.MatchPhase == MatchPhase.Completed) { break; }

        if(current.Owners[cell] != ProximityGameState.EmptyOwner) { continue; }

        byte actor = current.ActivePlayerId;
        byte tile = current.NextTileValue;
        if(actor == previousPlayer) { observedConsecutiveSamePlayer = true; }

        PlaceTileCommand cmd = new() { CommandId = commandId++ , TargetTick = current.SimulationTick , PlayerId = actor , CellIndex = cell , TileValue = tile };

        Assert.That(canonical.TrySubmitCommand(in cmd , out _) , Is.True);
        turnsTaken[actor]++;
        sumsReceived[actor] += tile;
        previousPlayer = actor;
      }

      Assert.That(canonical.CurrentState.MatchPhase , Is.EqualTo(MatchPhase.Completed));
      Assert.That(observedConsecutiveSamePlayer , Is.True);

      for(byte playerId = ProximityGameState.Player1Id ; playerId <= FourPlayers ; playerId++)
      {
        Assert.That(turnsTaken[playerId] , Is.EqualTo(ProximityGameState.MaxTileValue));
        Assert.That(sumsReceived[playerId] , Is.EqualTo(ExpectedTwentyOneZeroSum));
      }
    }

    [Test]
    public void MatchHandshakeAndLobbyCodec_ReplicateMatchRulesAndStateHashIdentically_WithZeroHeapAllocations()
    {
      WarmUpMatchRulesHotPaths();

      MatchRulesConfig rules = MatchRulesConfig.Create(randomTurns : true , enableHoles : true , MinHolesEight , MaxHolesTwentyFour);
      MatchHandshakePacket expected = new() { MatchSeed = TestSeed , PlayerCount = FourPlayers , AssignedPlayerId = ProximityGameState.Player2Id , TileBudget = ProximityGameState.MaxTileValue , HostPlayerId = ProximityGameState.Player1Id , RuleFlags = rules.RuleFlags , MinHoleCount = rules.MinHoleCount , MaxHoleCount = rules.MaxHoleCount };

      byte[] transportBuffer = new byte[ProximityPacketCodec.MaxPacketSize];
      byte[] lobbyBuffer = new byte[LobbyPacketCodec.MaxControlFrameSize];

      ProximityPacketCodec.TryEncodeMatchHandshake(in expected , transportBuffer , out _);
      ProximityPacketCodec.TryDecodeMatchHandshake(transportBuffer , out _);
      LobbyPacketCodec.TryEncodeMatchHandshake(in expected , lobbyBuffer , out _);
      LobbyPacketCodec.TryDecodeMatchHandshake(lobbyBuffer , out _);

      long allocatedBefore = GC.GetAllocatedBytesForCurrentThread();

      bool tEnc = ProximityPacketCodec.TryEncodeMatchHandshake(in expected , transportBuffer , out int tBytes);
      bool tDec = ProximityPacketCodec.TryDecodeMatchHandshake(transportBuffer.AsSpan(ZeroOffset , tBytes) , out MatchHandshakePacket decodedTransport);
      bool lEnc = LobbyPacketCodec.TryEncodeMatchHandshake(in expected , lobbyBuffer , out int lBytes);
      bool lDec = LobbyPacketCodec.TryDecodeMatchHandshake(lobbyBuffer.AsSpan(ZeroOffset , lBytes) , out MatchHandshakePacket decodedLobby);

      long allocatedBytes = GC.GetAllocatedBytesForCurrentThread() - allocatedBefore;

      Assert.That(allocatedBytes , Is.EqualTo(ZeroAllocatedBytes));
      Assert.That(tEnc && tDec && decodedTransport == expected , Is.True);
      Assert.That(lEnc && lDec && decodedLobby == expected , Is.True);

      // Verify state hash sensitivity to every new MatchRules state field
      ProximityRollbackReconciler reconciler = new();
      reconciler.Initialise(TestSeed , FourPlayers , ProximityGameState.UnlimitedTileBudget , rules);
      ProximityGameState baseline = reconciler.CurrentState;
      ulong baselineHash = baseline.ComputeStateHash();

      ProximityGameState mutatedHoles = baseline;
      mutatedHoles.HoleCount = ZeroCount;
      Assert.That(mutatedHoles.ComputeStateHash() , Is.Not.EqualTo(baselineHash));

      ProximityGameState mutatedFlags = baseline;
      mutatedFlags.RuleFlags = MatchRuleFlags.None;
      Assert.That(mutatedFlags.ComputeStateHash() , Is.Not.EqualTo(baselineHash));

      ProximityGameState mutatedTilesPerPlayer = baseline;
      mutatedTilesPerPlayer.TilesPerPlayer = SampleTileValue;
      Assert.That(mutatedTilesPerPlayer.ComputeStateHash() , Is.Not.EqualTo(baselineHash));

      ProximityGameState mutatedTurnPrng = baseline;
      mutatedTurnPrng.TurnPrng.NextUint();
      Assert.That(mutatedTurnPrng.ComputeStateHash() , Is.Not.EqualTo(baselineHash));

      ProximityGameState mutatedCursor = baseline;
      mutatedCursor.PlayerDeckCursors[ZeroOffset] = SampleTileValue;
      Assert.That(mutatedCursor.ComputeStateHash() , Is.Not.EqualTo(baselineHash));

      ProximityGameState mutatedDeck = baseline;
      mutatedDeck.PlayerDecks[CellIndexTwenty] = (byte)(baseline.PlayerDecks[CellIndexTwenty] == SampleTileValue ? OneStep : SampleTileValue);
      Assert.That(mutatedDeck.ComputeStateHash() , Is.Not.EqualTo(baselineHash));
    }

    [Test]
    public void ProximityBoardView_HoleCells_RenderCleanlyAndIgnoreHoverPreview_WithZeroHeapAllocations()
    {
      _boardHostObject = new("MatchRulesBoardViewTest");
      ProximityBoardView view = _boardHostObject.AddComponent<ProximityBoardView>();
      VisualElement root = new();
      view.InitialiseBoard(root);

      MatchRulesConfig rules = MatchRulesConfig.Create(randomTurns : false , enableHoles : true , SixteenHoles , SixteenHoles);
      ProximityRollbackReconciler reconciler = new();
      reconciler.Initialise(TestSeed , TwoPlayers , ProximityGameState.UnlimitedTileBudget , rules);
      ProximityGameState state = reconciler.CurrentState;

      byte holeCell = FindFirstCellByOwner(in state , ProximityGameState.HoleOwner);

      // Warm up UI Toolkit styling paths before measuring allocations
      view.RenderState(in state);
      view.HandleCellHoverEnter(holeCell);
      view.HandleCellHoverLeave(holeCell);

      Color holeColourBeforeHover = view.GetCell(holeCell).style.backgroundColor.value;

      long allocatedBefore = GC.GetAllocatedBytesForCurrentThread();

      view.RenderState(in state);
      view.HandleCellHoverEnter(holeCell);
      Color holeColourDuringHover = view.GetCell(holeCell).style.backgroundColor.value;
      view.HandleCellHoverLeave(holeCell);

      long allocatedBytes = GC.GetAllocatedBytesForCurrentThread() - allocatedBefore;

      Assert.That(allocatedBytes , Is.EqualTo(ZeroAllocatedBytes));
      Assert.That(holeColourDuringHover , Is.EqualTo(holeColourBeforeHover));
    }

    private static byte FindFirstCellByOwner(in ProximityGameState state , byte targetOwner)
    {
      for(byte i = StartIndex ; i < ProximityGameState.TotalCells ; i++)
      {
        if(state.Owners[i] == targetOwner) { return i; }
      }

      Assert.Fail("Expected cell owner not found on board.");
      return UnassignedValue;
    }

    private static byte FindEmptyCellAdjacentTo(in ProximityGameState state , byte anchorCell)
    {
      int ax = anchorCell % ProximityGameState.Columns;
      int ay = anchorCell / ProximityGameState.Columns;

      for(int dy = -OneStep ; dy <= OneStep ; dy++)
      {
        for(int dx = -OneStep ; dx <= OneStep ; dx++)
        {
          if(dx == ZeroCount && dy == ZeroCount) { continue; }

          int nx = ax + dx;
          int ny = ay + dy;
          if(nx < ZeroCount || nx >= ProximityGameState.Columns || ny < ZeroCount || ny >= ProximityGameState.Rows) { continue; }

          byte nIndex = (byte)((ny * ProximityGameState.Columns) + nx);
          if(state.Owners[nIndex] == ProximityGameState.EmptyOwner) { return nIndex; }
        }
      }

      Assert.Fail("No empty cell adjacent to anchor hole.");
      return UnassignedValue;
    }

    private static void WarmUpMatchRulesHotPaths()
    {
      MatchRulesConfig rules = MatchRulesConfig.Create(randomTurns : true , enableHoles : true , EightHoles , SixteenHoles);
      ProximityRollbackReconciler warmUp = new();
      warmUp.Initialise(TestSeed , FourPlayers , ProximityGameState.UnlimitedTileBudget , rules);
      ProximityGameState state = warmUp.CurrentState;
      _ = state.ComputeStateHash();

      byte emptyCell = FindFirstCellByOwner(in state , ProximityGameState.EmptyOwner);
      PlaceTileCommand cmd = new() { CommandId = CommandIdStart , TargetTick = state.SimulationTick , PlayerId = state.ActivePlayerId , CellIndex = emptyCell , TileValue = state.NextTileValue };

      _ = ProximityRuleset.ValidateMove(in state , in cmd);
      cmd.Execute(ref state);
      warmUp.TrySubmitCommand(in cmd , out _);
    }
  }
}