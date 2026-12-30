namespace Tests.Editor.Transport
{
  using NUnit.Framework;
  using Runtime.Lobby;
  using Runtime.State;
  using Runtime.Transport;
  using System;

  [TestFixture]
  public sealed class TransportVerificationTests
  {
    private const byte CellEight = 8;
    private const byte CellFive = 5;
    private const byte CellFour = 4;
    private const byte CellOne = 1;
    private const byte CellSeven = 7;
    private const byte CellSix = 6;
    private const byte CellThree = 3;
    private const byte CellTwo = 2;
    private const byte CellZero = 0;
    private const uint CommandIdSample = 17u;
    private const uint CorruptedSeed = 99991u;
    private const uint DigestIntervalOneTick = 1u;
    private const byte ExpectedOfflineTickThree = 3;
    private const uint ExpectedTickFive = 5u;
    private const uint ExpectedTickSix = 6u;
    private const uint ExpectedTickThree = 3u;
    private const uint ExpectedTickTwo = 2u;
    private const int HeaderProtocolOffset = 0;
    private const int HeaderTypeOffset = 1;
    private const byte InvalidProtocolVersion = 99;
    private const uint MatchSeed = 50501u;
    private const int MaxPumpTicks = 64;
    private const int MaxSustainedTurns = 16;
    private const byte MinOneCount = 1;
    private const uint SampleSequenceNumber = 42u;
    private const byte SampleTileValue = 12;
    private const int StartIndex = 0;
    private const byte TileBudgetFourPlayers = 24;
    private const int TruncateByOneByte = 1;
    private const long ZeroAllocatedBytes = 0L;
    private const int ZeroCount = 0;
    private const int ZeroOffset = 0;

    [Test]
    public void CodecIntegrity_AllTransportAndLobbyPackets_RoundTripAndRejectCorruptedOrTruncatedFrames_WithZeroHeapAllocations()
    {
      ProximityPeerSession sampleSession = new(new());
      sampleSession.StartOfflineMatch(MatchSeed , ProximityGameState.MaxPlayerCount);
      sampleSession.TrySubmitLocalMove(CellZero , out _);

      MatchHandshakePacket expectedHandshake = new() { MatchSeed = MatchSeed , PlayerCount = ProximityGameState.MaxPlayerCount , AssignedPlayerId = ProximityGameState.Player3Id , TileBudget = TileBudgetFourPlayers , HostPlayerId = ProximityGameState.Player1Id };

      CommandPacket expectedCommand = new() { SequenceNumber = SampleSequenceNumber , Command = new() { CommandId = CommandIdSample , TargetTick = ExpectedTickTwo , PlayerId = ProximityGameState.Player2Id , CellIndex = CellFive , TileValue = SampleTileValue } };

      StateHashDigestPacket expectedDigest = new() { SimulationTick = sampleSession.CurrentState.SimulationTick , StateHash = sampleSession.CurrentStateHash , SenderPlayerId = ProximityGameState.Player2Id };

      SnapshotResyncPacket expectedSnapshot = new() { AuthoritativeTick = sampleSession.CurrentState.SimulationTick , StateHash = sampleSession.CurrentStateHash , State = sampleSession.CurrentState };

      RelayFrameHeader expectedRelayHeader = new() { SenderPeerId = ProximityGameState.Player2Id , TargetPeerId = ProximityGameState.Player1Id , DeliveryMode = TransportDeliveryMode.Reliable };

      RoomSeatRoster expectedRoster = new() { AssignedPeerId = ProximityGameState.Player2Id , HostPeerId = ProximityGameState.Player1Id , MaxPlayerCount = ProximityGameState.MaxPlayerCount , OccupiedSeatMask = (byte)(RoomSeatRoster.CreateSeatBit(ProximityGameState.Player1Id) | RoomSeatRoster.CreateSeatBit(ProximityGameState.Player2Id)) , ReadySeatMask = RoomSeatRoster.CreateSeatBit(ProximityGameState.Player1Id) , Phase = LobbyRoomPhase.WaitingForPlayers };

      RoomRejoinAck expectedRejoinAck = new() { AssignedPeerId = ProximityGameState.Player2Id , HostPeerId = ProximityGameState.Player1Id , MaxPlayerCount = ProximityGameState.MaxPlayerCount , Phase = LobbyRoomPhase.InMatch };

      byte[] packetBuffer = new byte[ProximityPacketCodec.MaxPacketSize];
      byte[] relayBuffer = new byte[RelayFrameHeader.ByteSize];
      byte[] lobbyBuffer = new byte[LobbyPacketCodec.MaxControlFrameSize];

      // Warm up JIT
      ProximityPacketCodec.TryEncodeMatchHandshake(in expectedHandshake , packetBuffer , out _);
      ProximityPacketCodec.TryDecodeMatchHandshake(packetBuffer , out _);
      ProximityPacketCodec.TryEncodeCommand(in expectedCommand , packetBuffer , out _);
      ProximityPacketCodec.TryDecodeCommand(packetBuffer , out _);
      ProximityPacketCodec.TryEncodeStateHashDigest(in expectedDigest , packetBuffer , out _);
      ProximityPacketCodec.TryDecodeStateHashDigest(packetBuffer , out _);
      ProximityPacketCodec.TryEncodeSnapshotResync(in expectedSnapshot , packetBuffer , out _);
      ProximityPacketCodec.TryDecodeSnapshotResync(packetBuffer , out _);
      expectedRelayHeader.TryWriteTo(relayBuffer);
      RelayFrameHeader.TryReadFrom(relayBuffer , out _);
      LobbyPacketCodec.TryEncodeSeatRoster(in expectedRoster , lobbyBuffer , out _);
      LobbyPacketCodec.TryDecodeSeatRoster(lobbyBuffer , out _);
      LobbyPacketCodec.TryEncodeRejoinAck(in expectedRejoinAck , lobbyBuffer , out _);
      LobbyPacketCodec.TryDecodeRejoinAck(lobbyBuffer , out _);
      LobbyPacketCodec.TryEncodeRoomError(LobbyErrorCode.SeatUnavailable , lobbyBuffer , out _);
      LobbyPacketCodec.TryDecodeRoomError(lobbyBuffer , out _);

      long allocatedBefore = GC.GetAllocatedBytesForCurrentThread();

      bool hsEnc = ProximityPacketCodec.TryEncodeMatchHandshake(in expectedHandshake , packetBuffer , out int hsBytes);
      bool hsDec = ProximityPacketCodec.TryDecodeMatchHandshake(packetBuffer.AsSpan(ZeroOffset , hsBytes) , out MatchHandshakePacket decodedHs);
      bool truncatedHsRejected = !ProximityPacketCodec.TryDecodeMatchHandshake(packetBuffer.AsSpan(ZeroOffset , hsBytes - TruncateByOneByte) , out _);
      bool mismatchedTypeRejected = !ProximityPacketCodec.TryDecodeCommand(packetBuffer.AsSpan(ZeroOffset , hsBytes) , out _);

      packetBuffer[HeaderProtocolOffset] = InvalidProtocolVersion;
      bool badVersionRejected = !ProximityPacketCodec.TryDecodeMatchHandshake(packetBuffer.AsSpan(ZeroOffset , hsBytes) , out _);

      packetBuffer[HeaderProtocolOffset] = PacketHeader.CurrentProtocolVersion;
      packetBuffer[HeaderTypeOffset] = (byte)PacketType.None;
      bool noneTypeRejected = !ProximityPacketCodec.TryPeekHeader(packetBuffer.AsSpan(ZeroOffset , hsBytes) , out _);

      bool cmdEnc = ProximityPacketCodec.TryEncodeCommand(in expectedCommand , packetBuffer , out int cmdBytes);
      bool cmdDec = ProximityPacketCodec.TryDecodeCommand(packetBuffer.AsSpan(ZeroOffset , cmdBytes) , out CommandPacket decodedCmd);

      bool digestEnc = ProximityPacketCodec.TryEncodeStateHashDigest(in expectedDigest , packetBuffer , out int digestBytes);
      bool digestDec = ProximityPacketCodec.TryDecodeStateHashDigest(packetBuffer.AsSpan(ZeroOffset , digestBytes) , out StateHashDigestPacket decodedDigest);

      bool snapEnc = ProximityPacketCodec.TryEncodeSnapshotResync(in expectedSnapshot , packetBuffer , out int snapBytes);
      bool snapDec = ProximityPacketCodec.TryDecodeSnapshotResync(packetBuffer.AsSpan(ZeroOffset , snapBytes) , out SnapshotResyncPacket decodedSnap);

      bool relayEnc = expectedRelayHeader.TryWriteTo(relayBuffer);
      bool relayDec = RelayFrameHeader.TryReadFrom(relayBuffer , out RelayFrameHeader decodedRelay);

      bool rosterEnc = LobbyPacketCodec.TryEncodeSeatRoster(in expectedRoster , lobbyBuffer , out int rosterBytes);
      bool rosterDec = LobbyPacketCodec.TryDecodeSeatRoster(lobbyBuffer.AsSpan(ZeroOffset , rosterBytes) , out RoomSeatRoster decodedRoster);

      bool rejoinEnc = LobbyPacketCodec.TryEncodeRejoinAck(in expectedRejoinAck , lobbyBuffer , out int rejoinBytes);
      bool rejoinDec = LobbyPacketCodec.TryDecodeRejoinAck(lobbyBuffer.AsSpan(ZeroOffset , rejoinBytes) , out RoomRejoinAck decodedRejoin);

      bool errEnc = LobbyPacketCodec.TryEncodeRoomError(LobbyErrorCode.SeatUnavailable , lobbyBuffer , out int errBytes);
      bool errDec = LobbyPacketCodec.TryDecodeRoomError(lobbyBuffer.AsSpan(ZeroOffset , errBytes) , out LobbyErrorCode decodedErr);

      long allocatedBytes = GC.GetAllocatedBytesForCurrentThread() - allocatedBefore;

      Assert.That(allocatedBytes , Is.EqualTo(ZeroAllocatedBytes));
      Assert.That(hsEnc && hsDec && decodedHs == expectedHandshake , Is.True);
      Assert.That(truncatedHsRejected && mismatchedTypeRejected && badVersionRejected && noneTypeRejected , Is.True);
      Assert.That(cmdEnc && cmdDec && decodedCmd == expectedCommand , Is.True);
      Assert.That(digestEnc && digestDec && decodedDigest == expectedDigest , Is.True);
      Assert.That(snapEnc && snapDec && decodedSnap == expectedSnapshot , Is.True);
      Assert.That(relayEnc && relayDec && decodedRelay == expectedRelayHeader , Is.True);
      Assert.That(rosterEnc && rosterDec && decodedRoster == expectedRoster , Is.True);
      Assert.That(rejoinEnc && rejoinDec && decodedRejoin == expectedRejoinAck , Is.True);
      Assert.That(errEnc && errDec && decodedErr == LobbyErrorCode.SeatUnavailable , Is.True);
    }

    [TestCase((byte)2)]
    [TestCase((byte)3)]
    [TestCase((byte)4)]
    public void ImpairedVirtualTransport_LatencyJitterAndOutOfOrderDelivery_ConvergesAcrossTwoThreeAndFourPeers_WithZeroHeapAllocations(byte playerCount)
    {
      WarmUpImpairedHotPaths(playerCount);

      ImpairedVirtualTransportHub hub = new(NetworkImpairmentProfile.LatencyJitterAndDuplicates);
      ProximityPeerSession[] peers = CreateImpairedPeers(hub , playerCount);

      long allocatedBefore = GC.GetAllocatedBytesForCurrentThread();

      peers[StartIndex].StartHostMatch(MatchSeed , playerCount);
      PumpUntilQuiescent(hub , peers);

      byte cellCursor = CellZero;
      for(int round = StartIndex ; round < playerCount * 2 ; round++)
      {
        byte activePeerIndex = (byte)(round % playerCount);
        bool accepted = peers[activePeerIndex].TrySubmitLocalMove(cellCursor , out _);
        Assert.That(accepted , Is.True);
        cellCursor++;

        // Advance only until the next acting peer receives its turn so remaining peers absorb jittered/reordered frames
        byte nextPeerIndex = (byte)((round + 1) % playerCount);
        PumpUntilPeerTurn(hub , peers , nextPeerIndex , (byte)(nextPeerIndex + 1));
      }

      PumpUntilQuiescent(hub , peers);

      ulong expectedHash = peers[StartIndex].CurrentStateHash;
      uint expectedTick = (uint)(playerCount * 2);
      long allocatedBytes = GC.GetAllocatedBytesForCurrentThread() - allocatedBefore;

      Assert.That(allocatedBytes , Is.EqualTo(ZeroAllocatedBytes));
      Assert.That(hub.TotalDuplicatedCount , Is.GreaterThan(ZeroCount));
      Assert.That(peers[StartIndex].CurrentState.SimulationTick , Is.EqualTo(expectedTick));

      for(int i = StartIndex ; i < playerCount ; i++)
      {
        Assert.That(peers[i].CurrentState.SimulationTick , Is.EqualTo(expectedTick));
        Assert.That(peers[i].CurrentStateHash , Is.EqualTo(expectedHash));
        Assert.That(peers[i].Metrics.Status , Is.EqualTo(SessionSyncStatus.Synchronised));
      }
    }

    [Test]
    public void ImpairedVirtualTransport_UnreliableDigestPacketLoss_MaintainsMatchProgressAndEventuallyVerifiesParity_WithZeroHeapAllocations()
    {
      WarmUpImpairedHotPaths(ProximityGameState.MaxPlayerCount);

      ImpairedVirtualTransportHub hub = new(NetworkImpairmentProfile.UnreliableLossWithJitter);
      ProximityPeerSession[] peers = CreateImpairedPeers(hub , ProximityGameState.MaxPlayerCount);

      long allocatedBefore = GC.GetAllocatedBytesForCurrentThread();

      peers[StartIndex].StartHostMatch(MatchSeed , ProximityGameState.MaxPlayerCount);
      PumpUntilQuiescent(hub , peers);

      byte[] cells = { CellZero , CellOne , CellTwo , CellThree , CellFour , CellFive , CellSix , CellSeven };
      for(int i = StartIndex ; i < cells.Length ; i++)
      {
        int actorIndex = i % ProximityGameState.MaxPlayerCount;
        Assert.That(peers[actorIndex].TrySubmitLocalMove(cells[i] , out _) , Is.True);
        PumpUntilQuiescent(hub , peers);
      }

      ulong expectedHash = peers[StartIndex].CurrentStateHash;
      long allocatedBytes = GC.GetAllocatedBytesForCurrentThread() - allocatedBefore;

      Assert.That(allocatedBytes , Is.EqualTo(ZeroAllocatedBytes));
      Assert.That(hub.TotalDroppedCount , Is.GreaterThan(ZeroCount));
      Assert.That(peers[StartIndex].Metrics.VerifiedDigestCount , Is.GreaterThanOrEqualTo((uint)MinOneCount));

      for(int i = StartIndex ; i < ProximityGameState.MaxPlayerCount ; i++)
      {
        Assert.That(peers[i].CurrentStateHash , Is.EqualTo(expectedHash));
        Assert.That(peers[i].Metrics.Status , Is.EqualTo(SessionSyncStatus.Synchronised));
      }
    }

    [Test]
    public void DesyncDetectionAndRecovery_CorruptedPeerStateAcrossFourPeers_Triggers64BitHashDesyncAndAuthoritativeSnapshotResync_WithZeroHeapAllocations()
    {
      WarmUpImpairedHotPaths(ProximityGameState.MaxPlayerCount);

      // Build a diverged state at Tick 2 using a different seed so no private fields are touched
      ProximityPeerSession divergedSource = new(new());
      divergedSource.StartOfflineMatch(CorruptedSeed , ProximityGameState.MaxPlayerCount);
      divergedSource.TrySubmitLocalMove(CellZero , out _);
      divergedSource.TrySubmitLocalMove(CellOne , out _);
      ProximityGameState divergedTickTwoState = divergedSource.CurrentState;

      ImpairedVirtualTransportHub hub = new(NetworkImpairmentProfile.LatencyJitterAndDuplicates);
      ProximityPeerSession[] peers = CreateImpairedPeers(hub , ProximityGameState.MaxPlayerCount);

      peers[StartIndex].StartHostMatch(MatchSeed , ProximityGameState.MaxPlayerCount);
      PumpUntilQuiescent(hub , peers);

      // Advance cleanly to Tick 2
      Assert.That(peers[0].TrySubmitLocalMove(CellZero , out _) , Is.True);
      PumpUntilQuiescent(hub , peers);
      Assert.That(peers[1].TrySubmitLocalMove(CellOne , out _) , Is.True);
      PumpUntilQuiescent(hub , peers);

      // Warm up snapshot resync path on a throwaway session before zero-alloc measurement
      WarmUpDesyncRecoveryPath(in divergedTickTwoState);

      long allocatedBefore = GC.GetAllocatedBytesForCurrentThread();

      // Corrupt Peer 3 (index 2) at Tick 2 and send its corrupted 64-bit hash digest
      peers[2].Reconciler.ApplyAuthoritativeSnapshot(in divergedTickTwoState);
      bool digestSent = peers[2].TryBroadcastStateHashDigest(TransportDeliveryMode.Reliable);
      PumpUntilQuiescent(hub , peers);

      // Peer 3 must now be resynchronised and able to play Tick 2 cleanly
      bool recoveredMoveAccepted = peers[2].TrySubmitLocalMove(CellTwo , out _);
      PumpUntilQuiescent(hub , peers);

      ulong expectedHash = peers[StartIndex].CurrentStateHash;
      long allocatedBytes = GC.GetAllocatedBytesForCurrentThread() - allocatedBefore;

      Assert.That(allocatedBytes , Is.EqualTo(ZeroAllocatedBytes));
      Assert.That(digestSent , Is.True);
      Assert.That(recoveredMoveAccepted , Is.True);
      Assert.That(peers[StartIndex].Metrics.DesyncCount , Is.GreaterThanOrEqualTo((uint)MinOneCount));
      Assert.That(peers[StartIndex].Metrics.LastDesyncPeerId , Is.EqualTo(ProximityGameState.Player3Id));
      Assert.That(peers[StartIndex].Metrics.SnapshotsSent , Is.GreaterThanOrEqualTo((uint)MinOneCount));
      Assert.That(peers[2].Metrics.SnapshotsApplied , Is.GreaterThanOrEqualTo((uint)MinOneCount));
      Assert.That(peers[2].Metrics.Status , Is.EqualTo(SessionSyncStatus.Synchronised));
      Assert.That(peers[StartIndex].CurrentState.SimulationTick , Is.EqualTo(ExpectedTickThree));

      for(int i = StartIndex ; i < ProximityGameState.MaxPlayerCount ; i++) { Assert.That(peers[i].CurrentStateHash , Is.EqualTo(expectedHash)); }
    }

    [Test]
    public void DesyncRecovery_DroppedCommandPacket_RecoveredByAuthoritativeSnapshotResyncWithoutStallingMatch()
    {
      ImpairedVirtualTransportHub hub = new(NetworkImpairmentProfile.Ideal);
      ImpairedVirtualNetworkTransport t1 = hub.RegisterPeer(ProximityGameState.Player1Id);
      ImpairedVirtualNetworkTransport t2 = hub.RegisterPeer(ProximityGameState.Player2Id);
      ImpairedVirtualNetworkTransport t3 = hub.RegisterPeer(ProximityGameState.Player3Id);
      ImpairedVirtualNetworkTransport t4 = hub.RegisterPeer(ProximityGameState.Player4Id);

      ProximityPeerSession[] peers = { new(new() , t1 , ProximityGameState.Player1Id , DigestIntervalOneTick) , new(new() , t2 , ProximityGameState.Player1Id , DigestIntervalOneTick) , new(new() , t3 , ProximityGameState.Player1Id , DigestIntervalOneTick) , new(new() , t4 , ProximityGameState.Player1Id , DigestIntervalOneTick) };

      peers[0].StartHostMatch(MatchSeed , ProximityGameState.MaxPlayerCount);
      PumpUntilQuiescent(hub , peers);

      // Tick 0 (P1) and Tick 1 (P2) succeed for all 4 peers
      Assert.That(peers[0].TrySubmitLocalMove(CellZero , out _) , Is.True);
      PumpUntilQuiescent(hub , peers);
      Assert.That(peers[1].TrySubmitLocalMove(CellOne , out _) , Is.True);
      PumpUntilQuiescent(hub , peers);

      // Surgically drop P3's Tick 2 CommandPacket bound for P2 so P2 stalls at Tick 2 while P1/P3/P4 reach Tick 5
      hub.DropNextPacketForTarget(ProximityGameState.Player2Id);
      Assert.That(peers[2].TrySubmitLocalMove(CellTwo , out _) , Is.True);
      PumpUntilQuiescent(hub , peers);

      Assert.That(peers[3].TrySubmitLocalMove(CellThree , out _) , Is.True);
      PumpUntilQuiescent(hub , peers);

      Assert.That(peers[0].TrySubmitLocalMove(CellFour , out _) , Is.True);
      PumpUntilQuiescent(hub , peers);

      Assert.That(peers[0].CurrentState.SimulationTick , Is.EqualTo(ExpectedTickFive));
      Assert.That(peers[1].CurrentState.SimulationTick , Is.EqualTo(ExpectedTickTwo));

      // P2 issues a reliable resync digest probe to Host -> Host dispatches authoritative SnapshotResyncPacket
      byte[] probeBuffer = new byte[ProximityPacketCodec.StateHashDigestPacketSize];
      StateHashDigestPacket probe = new() { SimulationTick = peers[1].CurrentState.SimulationTick , StateHash = ~peers[1].CurrentStateHash , SenderPlayerId = ProximityGameState.Player2Id };

      Assert.That(ProximityPacketCodec.TryEncodeStateHashDigest(in probe , probeBuffer , out int probeBytes) , Is.True);
      Assert.That(t2.TrySend(ProximityGameState.Player1Id , probeBuffer.AsSpan(ZeroOffset , probeBytes) , TransportDeliveryMode.Reliable) , Is.True);
      PumpUntilQuiescent(hub , peers);

      Assert.That(peers[1].Metrics.SnapshotsApplied , Is.EqualTo((uint)MinOneCount));
      Assert.That(peers[1].CurrentState.SimulationTick , Is.EqualTo(ExpectedTickFive));
      Assert.That(peers[1].CurrentStateHash , Is.EqualTo(peers[0].CurrentStateHash));

      // P2 now plays Tick 5 without stalling the match
      Assert.That(peers[1].TrySubmitLocalMove(CellFive , out _) , Is.True);
      PumpUntilQuiescent(hub , peers);

      ulong expectedHash = peers[0].CurrentStateHash;
      Assert.That(peers[0].CurrentState.SimulationTick , Is.EqualTo(ExpectedTickSix));
      for(int i = StartIndex ; i < ProximityGameState.MaxPlayerCount ; i++) { Assert.That(peers[i].CurrentStateHash , Is.EqualTo(expectedHash)); }
    }

    [Test]
    public void SteamOfflineFallbackSafety_NullTransportAndDisconnectedTransport_RunLocalMatchSafelyWithZeroHeapAllocations()
    {
      // 1. Null-transport offline fallback (e.g. Steam offline / no relay configured)
      ProximityPeerSession offlineSession = new(new());
      offlineSession.StartOfflineMatch(MatchSeed , ProximityGameState.MinPlayerCount);
      offlineSession.TrySubmitLocalMove(CellZero , out _);
      offlineSession.Poll();
      offlineSession.TryBroadcastStateHashDigest();

      offlineSession.StartOfflineMatch(MatchSeed , ProximityGameState.MinPlayerCount);

      long allocatedBefore = GC.GetAllocatedBytesForCurrentThread();

      bool isOnlineNull = offlineSession.IsOnline;
      bool move1 = offlineSession.TrySubmitLocalMove(CellZero , out _);
      bool move2 = offlineSession.TrySubmitLocalMove(CellOne , out _);
      bool move3 = offlineSession.TrySubmitLocalMove(CellTwo , out _);
      int polledNull = offlineSession.Poll();
      bool digestNull = offlineSession.TryBroadcastStateHashDigest();

      long allocatedBytes = GC.GetAllocatedBytesForCurrentThread() - allocatedBefore;

      Assert.That(allocatedBytes , Is.EqualTo(ZeroAllocatedBytes));
      Assert.That(isOnlineNull , Is.False);
      Assert.That(move1 && move2 && move3 , Is.True);
      Assert.That(polledNull , Is.EqualTo(ZeroCount));
      Assert.That(digestNull , Is.False);
      Assert.That(offlineSession.CurrentState.SimulationTick , Is.EqualTo((uint)ExpectedOfflineTickThree));

      // 2. Disconnected transport fallback safety
      ImpairedVirtualTransportHub hub = new(NetworkImpairmentProfile.Ideal);
      ImpairedVirtualNetworkTransport disconnectedTransport = hub.RegisterPeer(ProximityGameState.Player1Id);
      disconnectedTransport.SetConnected(false);

      ProximityPeerSession disconnectedSession = new(new() , disconnectedTransport);
      Assert.That(disconnectedSession.IsOnline , Is.False);
      Assert.That(disconnectedSession.StartHostMatch(MatchSeed , ProximityGameState.MinPlayerCount) , Is.True);
      Assert.That(disconnectedSession.Poll() , Is.EqualTo(ZeroCount));
      Assert.That(disconnectedSession.TryBroadcastStateHashDigest() , Is.False);
      Assert.That(disconnectedSession.TrySubmitLocalMove(CellZero , out _) , Is.False);

      // Reconnecting restores online play cleanly without recreating the session
      disconnectedTransport.SetConnected(true);
      Assert.That(disconnectedSession.IsOnline , Is.True);
      Assert.That(disconnectedSession.TrySubmitLocalMove(CellZero , out _) , Is.True);
    }

    [Test]
    public void TransportHotPaths_SustainedMultiPeerTraffic_MaintainsZeroHeapAllocationsAcrossCodecAndRouting()
    {
      WarmUpImpairedHotPaths(ProximityGameState.MaxPlayerCount);

      ImpairedVirtualTransportHub hub = new(NetworkImpairmentProfile.LatencyJitterAndDuplicates);
      ProximityPeerSession[] peers = CreateImpairedPeers(hub , ProximityGameState.MaxPlayerCount);

      peers[StartIndex].StartHostMatch(MatchSeed , ProximityGameState.MaxPlayerCount);
      PumpUntilQuiescent(hub , peers);

      long allocatedBefore = GC.GetAllocatedBytesForCurrentThread();

      for(int turn = StartIndex ; turn < MaxSustainedTurns ; turn++)
      {
        int actorIndex = turn % ProximityGameState.MaxPlayerCount;
        Assert.That(peers[actorIndex].TrySubmitLocalMove((byte)turn , out _) , Is.True);
        PumpUntilQuiescent(hub , peers);
      }

      ulong expectedHash = peers[StartIndex].CurrentStateHash;
      long allocatedBytes = GC.GetAllocatedBytesForCurrentThread() - allocatedBefore;

      Assert.That(allocatedBytes , Is.EqualTo(ZeroAllocatedBytes));
      Assert.That(peers[StartIndex].CurrentState.SimulationTick , Is.EqualTo((uint)MaxSustainedTurns));

      for(int i = StartIndex ; i < ProximityGameState.MaxPlayerCount ; i++) { Assert.That(peers[i].CurrentStateHash , Is.EqualTo(expectedHash)); }
    }

    private static ProximityPeerSession[] CreateImpairedPeers(ImpairedVirtualTransportHub hub , byte playerCount)
    {
      ProximityPeerSession[] peers = new ProximityPeerSession[playerCount];
      for(int i = StartIndex ; i < playerCount ; i++)
      {
        byte peerId = (byte)(i + 1);
        ImpairedVirtualNetworkTransport transport = hub.RegisterPeer(peerId);
        peers[i] = new(new() , transport , ProximityGameState.Player1Id , DigestIntervalOneTick);
      }

      return peers;
    }

    private static void PumpUntilQuiescent(ImpairedVirtualTransportHub hub , ProximityPeerSession[] peers)
    {
      for(int tick = StartIndex ; tick < MaxPumpTicks ; tick++)
      {
        hub.AdvanceTick();
        int totalProcessed = ZeroCount;
        for(int i = StartIndex ; i < peers.Length ; i++) { totalProcessed += peers[i].Poll(); }

        if(hub.InFlightCount == ZeroCount && totalProcessed == ZeroCount) { break; }
      }
    }

    private static void PumpUntilPeerTurn(ImpairedVirtualTransportHub hub , ProximityPeerSession[] peers , int peerIndex , byte expectedPlayerId)
    {
      for(int tick = StartIndex ; tick < MaxPumpTicks ; tick++)
      {
        hub.AdvanceTick();
        for(int i = StartIndex ; i < peers.Length ; i++) { peers[i].Poll(); }

        if(peers[peerIndex].CurrentState.ActivePlayerId == expectedPlayerId) { break; }
      }
    }

    private static void WarmUpImpairedHotPaths(byte playerCount)
    {
      ImpairedVirtualTransportHub hub = new(NetworkImpairmentProfile.LatencyJitterAndDuplicates);
      ProximityPeerSession[] peers = CreateImpairedPeers(hub , playerCount);
      peers[StartIndex].StartHostMatch(MatchSeed , playerCount);
      PumpUntilQuiescent(hub , peers);
      peers[StartIndex].TrySubmitLocalMove(CellEight , out _);
      PumpUntilQuiescent(hub , peers);
    }

    private static void WarmUpDesyncRecoveryPath(in ProximityGameState divergedState)
    {
      ImpairedVirtualTransportHub hub = new(NetworkImpairmentProfile.Ideal);
      ProximityPeerSession[] peers = CreateImpairedPeers(hub , ProximityGameState.MinPlayerCount);
      peers[0].StartHostMatch(MatchSeed , ProximityGameState.MinPlayerCount);
      PumpUntilQuiescent(hub , peers);
      peers[0].TrySubmitLocalMove(CellZero , out _);
      PumpUntilQuiescent(hub , peers);
      peers[1].TrySubmitLocalMove(CellOne , out _);
      PumpUntilQuiescent(hub , peers);
      peers[1].Reconciler.ApplyAuthoritativeSnapshot(in divergedState);
      peers[1].TryBroadcastStateHashDigest(TransportDeliveryMode.Reliable);
      PumpUntilQuiescent(hub , peers);
    }
  }
}