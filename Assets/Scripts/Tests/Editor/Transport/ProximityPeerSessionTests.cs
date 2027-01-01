namespace Tests.Editor.Transport
{
  using NUnit.Framework;
  using Runtime.Commands;
  using Runtime.Simulation;
  using Runtime.State;
  using Runtime.Transport;
  using System;

  [TestFixture]
  public sealed class ProximityPeerSessionTests
  {
    private const byte CellOne = 1;
    private const byte CellThree = 3;
    private const byte CellTwo = 2;
    private const byte CellZero = 0;
    private const uint CommandIdOne = 1u;
    private const uint CommandIdThree = 3u;
    private const byte CorruptedCellValue = 99;
    private const ulong CorruptedHashDelta = 1UL;
    private const uint DigestIntervalOneTick = 1u;
    private const uint ExpectedOneCount = 1u;
    private const uint ExpectedTickFour = 4u;
    private const uint ExpectedTickThree = 3u;
    private const uint ExpectedTickTwo = 2u;
    private const uint ExpectedZeroCount = 0u;
    private const uint SequenceNumberOne = 1u;
    private const uint TestSeed = 1337u;
    private const byte ThreePlayers = 3;
    private const uint TickOne = 1u;
    private const uint TickZero = 0u;
    private const byte TileValueTen = 10;
    private const long ZeroAllocatedBytes = 0L;
    private const int ZeroOffset = 0;

    [Test]
    public void OfflineSession_ExecutesLocalLoopbackMovesWithoutTransport_WithZeroHeapAllocations()
    {
      WarmUpJitPaths();

      ProximityRollbackReconciler reconciler = new();
      ProximityPeerSession offlineSession = new(reconciler);
      offlineSession.StartOfflineMatch(TestSeed , ProximityGameState.MinPlayerCount);

      long allocatedBefore = GC.GetAllocatedBytesForCurrentThread();

      bool moveOneAccepted = offlineSession.TrySubmitLocalMove(CellZero , out bool rollbackOne);
      bool moveTwoAccepted = offlineSession.TrySubmitLocalMove(CellOne , out bool rollbackTwo);
      int polled = offlineSession.Poll();

      long allocatedBytes = GC.GetAllocatedBytesForCurrentThread() - allocatedBefore;

      Assert.That(allocatedBytes , Is.EqualTo(ZeroAllocatedBytes));
      Assert.That(offlineSession.IsOnline , Is.False);
      Assert.That(moveOneAccepted , Is.True);
      Assert.That(moveTwoAccepted , Is.True);
      Assert.That(rollbackOne , Is.False);
      Assert.That(rollbackTwo , Is.False);
      Assert.That(polled , Is.EqualTo(ZeroOffset));
      Assert.That(offlineSession.CurrentState.SimulationTick , Is.EqualTo(ExpectedTickTwo));
      Assert.That(offlineSession.Metrics.DesyncCount , Is.EqualTo(ExpectedZeroCount));
    }

    [Test]
    public void FourPeerSession_HandshakeAndTurnCycledCommands_ConvergeToIdentical64BitHash_WithZeroHeapAllocations()
    {
      WarmUpJitPaths();

      LoopbackTransportHub hub = new();
      ProximityPeerSession peer1 = new(new() , hub.RegisterPeer(ProximityGameState.Player1Id) , ProximityGameState.Player1Id , DigestIntervalOneTick);
      ProximityPeerSession peer2 = new(new() , hub.RegisterPeer(ProximityGameState.Player2Id) , ProximityGameState.Player1Id , DigestIntervalOneTick);
      ProximityPeerSession peer3 = new(new() , hub.RegisterPeer(ProximityGameState.Player3Id) , ProximityGameState.Player1Id , DigestIntervalOneTick);
      ProximityPeerSession peer4 = new(new() , hub.RegisterPeer(ProximityGameState.Player4Id) , ProximityGameState.Player1Id , DigestIntervalOneTick);

      long allocatedBefore = GC.GetAllocatedBytesForCurrentThread();

      bool handshakeSent = peer1.StartHostMatch(TestSeed , ProximityGameState.MaxPlayerCount);
      peer2.Poll();
      peer3.Poll();
      peer4.Poll();

      bool p1Moved = peer1.TrySubmitLocalMove(CellZero , out _);
      PollAll(peer1 , peer2 , peer3 , peer4);

      bool p2Moved = peer2.TrySubmitLocalMove(CellOne , out _);
      PollAll(peer1 , peer2 , peer3 , peer4);

      bool p3Moved = peer3.TrySubmitLocalMove(CellTwo , out _);
      PollAll(peer1 , peer2 , peer3 , peer4);

      bool p4Moved = peer4.TrySubmitLocalMove(CellThree , out _);
      PollAll(peer1 , peer2 , peer3 , peer4);
      PollAll(peer1 , peer2 , peer3 , peer4);

      ulong expectedHash = peer1.CurrentStateHash;
      long allocatedBytes = GC.GetAllocatedBytesForCurrentThread() - allocatedBefore;

      Assert.That(allocatedBytes , Is.EqualTo(ZeroAllocatedBytes));
      Assert.That(handshakeSent , Is.True);
      Assert.That(p1Moved && p2Moved && p3Moved && p4Moved , Is.True);
      Assert.That(peer1.CurrentState.SimulationTick , Is.EqualTo(ExpectedTickFour));
      Assert.That(peer2.LocalPlayerId , Is.EqualTo(ProximityGameState.Player2Id));
      Assert.That(peer3.LocalPlayerId , Is.EqualTo(ProximityGameState.Player3Id));
      Assert.That(peer4.LocalPlayerId , Is.EqualTo(ProximityGameState.Player4Id));
      Assert.That(peer2.CurrentStateHash , Is.EqualTo(expectedHash));
      Assert.That(peer3.CurrentStateHash , Is.EqualTo(expectedHash));
      Assert.That(peer4.CurrentStateHash , Is.EqualTo(expectedHash));
      Assert.That(peer1.Metrics.DesyncCount , Is.EqualTo(ExpectedZeroCount));
      Assert.That(peer2.Metrics.DesyncCount , Is.EqualTo(ExpectedZeroCount));
      Assert.That(peer3.Metrics.DesyncCount , Is.EqualTo(ExpectedZeroCount));
      Assert.That(peer4.Metrics.DesyncCount , Is.EqualTo(ExpectedZeroCount));
      Assert.That(peer1.Metrics.VerifiedDigestCount , Is.GreaterThan(ExpectedZeroCount));
    }

    [Test]
    public void ClientDesyncDigest_TriggersHostAuthoritativeSnapshotResync_WithZeroHeapAllocations()
    {
      WarmUpJitPaths();

      LoopbackTransportHub hub = new();
      ProximityRollbackReconciler hostReconciler = new();
      ProximityRollbackReconciler clientReconciler = new();
      ProximityPeerSession host = new(hostReconciler , hub.RegisterPeer(ProximityGameState.Player1Id) , ProximityGameState.Player1Id , DigestIntervalOneTick);
      ProximityPeerSession client = new(clientReconciler , hub.RegisterPeer(ProximityGameState.Player2Id) , ProximityGameState.Player1Id , DigestIntervalOneTick);

      host.StartHostMatch(TestSeed , ProximityGameState.MinPlayerCount);
      client.Poll();

      host.TrySubmitLocalMove(CellZero , out _);
      client.Poll();
      host.Poll();

      client.TrySubmitLocalMove(CellOne , out _);
      host.Poll();
      client.Poll();

      // Corrupt client state at the same tick
      ProximityGameState corruptedState = clientReconciler.CurrentState;
      corruptedState.Values[CellZero] = CorruptedCellValue;
      clientReconciler.ApplyAuthoritativeSnapshot(in corruptedState);

      Assert.That(client.CurrentStateHash , Is.Not.EqualTo(host.CurrentStateHash));

      long allocatedBefore = GC.GetAllocatedBytesForCurrentThread();

      client.TryBroadcastStateHashDigest(TransportDeliveryMode.Reliable);
      host.Poll();
      client.Poll();
      host.Poll();

      long allocatedBytes = GC.GetAllocatedBytesForCurrentThread() - allocatedBefore;

      Assert.That(allocatedBytes , Is.EqualTo(ZeroAllocatedBytes));
      Assert.That(host.Metrics.DesyncCount , Is.EqualTo(ExpectedOneCount));
      Assert.That(host.Metrics.LastDesyncTick , Is.EqualTo(ExpectedTickTwo));
      Assert.That(host.Metrics.LastDesyncPeerId , Is.EqualTo(ProximityGameState.Player2Id));
      Assert.That(host.Metrics.SnapshotsSent , Is.EqualTo(ExpectedOneCount));
      Assert.That(client.Metrics.SnapshotsApplied , Is.EqualTo(ExpectedOneCount));
      Assert.That(client.Metrics.Status , Is.EqualTo(SessionSyncStatus.Synchronised));
      Assert.That(host.Metrics.Status , Is.EqualTo(SessionSyncStatus.Synchronised));
      Assert.That(client.CurrentStateHash , Is.EqualTo(host.CurrentStateHash));
      Assert.That(client.CurrentState.Equals(host.CurrentState) , Is.True);
    }

    [Test]
    public void HostDigestMismatchOnClient_InitiatesResyncAndRestoresStateParity_WithZeroHeapAllocations()
    {
      WarmUpJitPaths();

      LoopbackTransportHub hub = new();
      ProximityRollbackReconciler hostReconciler = new();
      ProximityRollbackReconciler clientReconciler = new();
      ProximityPeerSession host = new(hostReconciler , hub.RegisterPeer(ProximityGameState.Player1Id) , ProximityGameState.Player1Id , DigestIntervalOneTick);
      ProximityPeerSession client = new(clientReconciler , hub.RegisterPeer(ProximityGameState.Player2Id) , ProximityGameState.Player1Id , DigestIntervalOneTick);

      host.StartHostMatch(TestSeed , ProximityGameState.MinPlayerCount);
      client.Poll();

      host.TrySubmitLocalMove(CellZero , out _);
      client.Poll();
      host.Poll();

      // Corrupt client state before host sends its digest
      ProximityGameState corruptedState = clientReconciler.CurrentState;
      corruptedState.Values[CellZero] = CorruptedCellValue;
      clientReconciler.ApplyAuthoritativeSnapshot(in corruptedState);

      long allocatedBefore = GC.GetAllocatedBytesForCurrentThread();

      host.TryBroadcastStateHashDigest(TransportDeliveryMode.Reliable);
      client.Poll();
      host.Poll();
      client.Poll();
      host.Poll();

      long allocatedBytes = GC.GetAllocatedBytesForCurrentThread() - allocatedBefore;

      Assert.That(allocatedBytes , Is.EqualTo(ZeroAllocatedBytes));
      Assert.That(client.Metrics.DesyncCount , Is.EqualTo(ExpectedOneCount));
      Assert.That(host.Metrics.DesyncCount , Is.EqualTo(ExpectedOneCount));
      Assert.That(host.Metrics.SnapshotsSent , Is.EqualTo(ExpectedOneCount));
      Assert.That(client.Metrics.SnapshotsApplied , Is.EqualTo(ExpectedOneCount));
      Assert.That(client.Metrics.Status , Is.EqualTo(SessionSyncStatus.Synchronised));
      Assert.That(client.CurrentStateHash , Is.EqualTo(host.CurrentStateHash));
    }

    [Test]
    public void HistoricalTickDigestMismatch_DetectedAgainstHostSnapshotBufferAndRecovered()
    {
      LoopbackTransportHub hub = new();
      ProximityRollbackReconciler hostReconciler = new();
      ProximityRollbackReconciler clientReconciler = new();
      ProximityPeerSession host = new(hostReconciler , hub.RegisterPeer(ProximityGameState.Player1Id) , ProximityGameState.Player1Id , DigestIntervalOneTick);
      ProximityPeerSession client = new(clientReconciler , hub.RegisterPeer(ProximityGameState.Player2Id) , ProximityGameState.Player1Id , DigestIntervalOneTick);

      host.StartHostMatch(TestSeed , ProximityGameState.MinPlayerCount);
      client.Poll();

      host.TrySubmitLocalMove(CellZero , out _);
      client.Poll();
      host.Poll();

      client.TrySubmitLocalMove(CellOne , out _);
      host.Poll();
      client.Poll();

      // Corrupt client at Tick 2 while host advances locally to Tick 3 (simulating an in-flight move)
      ProximityGameState corruptedTickTwo = clientReconciler.CurrentState;
      corruptedTickTwo.Values[CellZero] = CorruptedCellValue;
      clientReconciler.ApplyAuthoritativeSnapshot(in corruptedTickTwo);

      PlaceTileCommand hostMoveThree = new() { CommandId = CommandIdThree , TargetTick = ExpectedTickTwo , PlayerId = ProximityGameState.Player1Id , CellIndex = CellTwo , TileValue = host.CurrentState.NextTileValue };
      hostReconciler.TrySubmitCommand(in hostMoveThree , out _);
      Assert.That(host.CurrentState.SimulationTick , Is.EqualTo(ExpectedTickThree));

      // Client sends Tick 2 digest; host verifies against its Tick 2 snapshot and resyncs client to Tick 3
      client.TryBroadcastStateHashDigest(TransportDeliveryMode.Reliable);
      host.Poll();
      client.Poll();
      host.Poll();

      Assert.That(host.Metrics.DesyncCount , Is.EqualTo(ExpectedOneCount));
      Assert.That(host.Metrics.LastDesyncTick , Is.EqualTo(ExpectedTickTwo));
      Assert.That(client.Metrics.SnapshotsApplied , Is.EqualTo(ExpectedOneCount));
      Assert.That(client.CurrentState.SimulationTick , Is.EqualTo(ExpectedTickThree));
      Assert.That(client.CurrentStateHash , Is.EqualTo(host.CurrentStateHash));
      Assert.That(host.Metrics.Status , Is.EqualTo(SessionSyncStatus.Synchronised));
      Assert.That(client.Metrics.Status , Is.EqualTo(SessionSyncStatus.Synchronised));
    }

    [Test]
    public void SecurityGuards_RejectNonHostResyncCorruptedSnapshotHashAndSpoofedSeatCommands()
    {
      LoopbackTransportHub hub = new();
      LoopbackNetworkTransport hostTransport = hub.RegisterPeer(ProximityGameState.Player1Id);
      LoopbackNetworkTransport peer2Transport = hub.RegisterPeer(ProximityGameState.Player2Id);
      LoopbackNetworkTransport peer3Transport = hub.RegisterPeer(ProximityGameState.Player3Id);

      ProximityPeerSession host = new(new() , hostTransport , ProximityGameState.Player1Id , DigestIntervalOneTick);
      ProximityPeerSession peer2 = new(new() , peer2Transport , ProximityGameState.Player1Id , DigestIntervalOneTick);
      ProximityPeerSession peer3 = new(new() , peer3Transport , ProximityGameState.Player1Id , DigestIntervalOneTick);

      host.StartHostMatch(TestSeed , ThreePlayers);
      peer2.Poll();
      peer3.Poll();

      ulong initialHash = peer2.CurrentStateHash;
      byte[] buffer = new byte[ProximityPacketCodec.MaxPacketSize];

      // 1. Non-host (peer 3) tries to push a SnapshotResyncPacket to peer 2 -> rejected
      ProximityGameState forgedState = peer2.CurrentState;
      forgedState.Values[CellZero] = CorruptedCellValue;
      SnapshotResyncPacket forgedResync = new() { AuthoritativeTick = forgedState.SimulationTick , StateHash = forgedState.ComputeStateHash() , State = forgedState };
      ProximityPacketCodec.TryEncodeSnapshotResync(in forgedResync , buffer , out int forgedBytes);
      peer3Transport.TrySend(ProximityGameState.Player2Id , new ReadOnlySpan<byte>(buffer , ZeroOffset , forgedBytes) , TransportDeliveryMode.Reliable);
      peer2.Poll();

      Assert.That(peer2.Metrics.SnapshotsApplied , Is.EqualTo(ExpectedZeroCount));
      Assert.That(peer2.CurrentStateHash , Is.EqualTo(initialHash));

      // 2. Host sends a SnapshotResyncPacket with mismatched StateHash -> rejected
      SnapshotResyncPacket corruptedHashResync = new() { AuthoritativeTick = forgedState.SimulationTick , StateHash = forgedState.ComputeStateHash() ^ CorruptedHashDelta , State = forgedState };
      ProximityPacketCodec.TryEncodeSnapshotResync(in corruptedHashResync , buffer , out int badHashBytes);
      hostTransport.TrySend(ProximityGameState.Player2Id , new ReadOnlySpan<byte>(buffer , ZeroOffset , badHashBytes) , TransportDeliveryMode.Reliable);
      peer2.Poll();

      Assert.That(peer2.Metrics.SnapshotsApplied , Is.EqualTo(ExpectedZeroCount));
      Assert.That(peer2.CurrentStateHash , Is.EqualTo(initialHash));

      // 3. Peer 3 spoofs a CommandPacket claiming to be Player 1 -> rejected by peer 2 and host
      CommandPacket spoofedCommand = new() { SequenceNumber = SequenceNumberOne , Command = new() { CommandId = CommandIdOne , TargetTick = TickZero , PlayerId = ProximityGameState.Player1Id , CellIndex = CellZero , TileValue = TileValueTen } };
      ProximityPacketCodec.TryEncodeCommand(in spoofedCommand , buffer , out int spoofedBytes);
      peer3Transport.TryBroadcast(new ReadOnlySpan<byte>(buffer , ZeroOffset , spoofedBytes) , TransportDeliveryMode.Reliable);
      peer2.Poll();
      host.Poll();

      Assert.That(peer2.CurrentState.SimulationTick , Is.EqualTo(TickZero));
      Assert.That(host.CurrentState.SimulationTick , Is.EqualTo(TickZero));
      Assert.That(peer2.Metrics.CommandsReceived , Is.EqualTo(ExpectedZeroCount));
      Assert.That(host.Metrics.CommandsReceived , Is.EqualTo(ExpectedZeroCount));
    }

    [Test]
    public void RemoteHoverPreview_BroadcastAndClear_UpdatesPeerWithoutMutatingSimulationOrAllocating()
    {
      WarmUpJitPaths();

      LoopbackTransportHub hub = new();
      ProximityPeerSession host = new(new() , hub.RegisterPeer(ProximityGameState.Player1Id) , ProximityGameState.Player1Id , DigestIntervalOneTick);
      ProximityPeerSession client = new(new() , hub.RegisterPeer(ProximityGameState.Player2Id) , ProximityGameState.Player1Id , DigestIntervalOneTick);

      host.StartHostMatch(TestSeed , ProximityGameState.MinPlayerCount);
      client.Poll();

      uint initialTick = client.CurrentState.SimulationTick;
      ulong initialHostHash = host.CurrentStateHash;
      ulong initialClientHash = client.CurrentStateHash;
      uint initialCommandsSent = host.Metrics.CommandsSent;
      uint initialCommandsReceived = client.Metrics.CommandsReceived;

      long allocatedBefore = GC.GetAllocatedBytesForCurrentThread();

      bool hoverSent = host.TrySendHoverPreview(CellTwo);
      client.Poll();

      bool hasHoverAfterSend = client.HasRemoteHoverPreview;
      byte hoveredPlayerAfterSend = client.RemoteHoveredPlayerId;
      byte hoveredCellAfterSend = client.RemoteHoveredCellIndex;

      bool clearSent = host.TryClearHoverPreview();
      client.Poll();

      bool hasHoverAfterClear = client.HasRemoteHoverPreview;
      byte hoveredCellAfterClear = client.RemoteHoveredCellIndex;

      long allocatedBytes = GC.GetAllocatedBytesForCurrentThread() - allocatedBefore;

      Assert.That(allocatedBytes , Is.EqualTo(ZeroAllocatedBytes));
      Assert.That(hoverSent , Is.True);
      Assert.That(hasHoverAfterSend , Is.True);
      Assert.That(hoveredPlayerAfterSend , Is.EqualTo(ProximityGameState.Player1Id));
      Assert.That(hoveredCellAfterSend , Is.EqualTo(CellTwo));
      Assert.That(clearSent , Is.True);
      Assert.That(hasHoverAfterClear , Is.False);
      Assert.That(hoveredCellAfterClear , Is.EqualTo(HoverPreviewPacket.ClearedCellIndex));
      Assert.That(client.CurrentState.SimulationTick , Is.EqualTo(initialTick));
      Assert.That(client.CurrentStateHash , Is.EqualTo(initialClientHash));
      Assert.That(host.CurrentStateHash , Is.EqualTo(initialHostHash));
      Assert.That(host.Metrics.CommandsSent , Is.EqualTo(initialCommandsSent));
      Assert.That(client.Metrics.CommandsReceived , Is.EqualTo(initialCommandsReceived));
      Assert.That(client.Metrics.DesyncCount , Is.EqualTo(ExpectedZeroCount));
    }

    [Test]
    public void RemoteHoverPreview_ClearsOnMoveAndRejectsInactiveSpoofedStaleOrOccupiedTargets()
    {
      LoopbackTransportHub hub = new();
      LoopbackNetworkTransport hostTransport = hub.RegisterPeer(ProximityGameState.Player1Id);
      LoopbackNetworkTransport peer2Transport = hub.RegisterPeer(ProximityGameState.Player2Id);
      LoopbackNetworkTransport peer3Transport = hub.RegisterPeer(ProximityGameState.Player3Id);

      ProximityPeerSession host = new(new() , hostTransport , ProximityGameState.Player1Id , DigestIntervalOneTick);
      ProximityPeerSession peer2 = new(new() , peer2Transport , ProximityGameState.Player1Id , DigestIntervalOneTick);
      ProximityPeerSession peer3 = new(new() , peer3Transport , ProximityGameState.Player1Id , DigestIntervalOneTick);

      host.StartHostMatch(TestSeed , ThreePlayers);
      peer2.Poll();
      peer3.Poll();

      byte[] buffer = new byte[ProximityPacketCodec.MaxPacketSize];
      byte outOfBoundsCell = (byte)ProximityGameState.TotalCells;

      // 1. Inactive seat cannot send hover previews during Player 1's turn
      Assert.That(peer2.TrySendHoverPreview(CellOne) , Is.False);
      host.Poll();
      Assert.That(host.HasRemoteHoverPreview , Is.False);

      // 2. Out-of-bounds cell index rejected locally
      Assert.That(host.TrySendHoverPreview(outOfBoundsCell) , Is.False);

      // 3. Peer 3 spoofs Player 1 hover -> rejected
      HoverPreviewPacket spoofedHover = new() { SimulationTick = TickZero , SenderPlayerId = ProximityGameState.Player1Id , CellIndex = CellTwo };
      ProximityPacketCodec.TryEncodeHoverPreview(in spoofedHover , buffer , out int spoofedBytes);
      peer3Transport.TryBroadcast(new ReadOnlySpan<byte>(buffer , ZeroOffset , spoofedBytes) , TransportDeliveryMode.Unreliable);
      peer2.Poll();
      host.Poll();
      Assert.That(peer2.HasRemoteHoverPreview , Is.False);
      Assert.That(host.HasRemoteHoverPreview , Is.False);

      // 4. Stale/future tick hover from active seat -> rejected
      HoverPreviewPacket mismatchedTickHover = new() { SimulationTick = TickOne , SenderPlayerId = ProximityGameState.Player1Id , CellIndex = CellTwo };
      ProximityPacketCodec.TryEncodeHoverPreview(in mismatchedTickHover , buffer , out int staleBytes);
      hostTransport.TryBroadcast(new ReadOnlySpan<byte>(buffer , ZeroOffset , staleBytes) , TransportDeliveryMode.Unreliable);
      peer2.Poll();
      Assert.That(peer2.HasRemoteHoverPreview , Is.False);

      // 5. Valid Player 1 hover displays on Peer 2, then clears immediately when Player 1 commits the move
      Assert.That(host.TrySendHoverPreview(CellZero) , Is.True);
      peer2.Poll();
      Assert.That(peer2.HasRemoteHoverPreview , Is.True);
      Assert.That(peer2.RemoteHoveredPlayerId , Is.EqualTo(ProximityGameState.Player1Id));
      Assert.That(peer2.RemoteHoveredCellIndex , Is.EqualTo(CellZero));

      Assert.That(host.TrySubmitLocalMove(CellZero , out _) , Is.True);
      peer2.Poll();
      peer3.Poll();
      host.Poll();
      Assert.That(peer2.HasRemoteHoverPreview , Is.False);
      Assert.That(peer2.RemoteHoveredCellIndex , Is.EqualTo(HoverPreviewPacket.ClearedCellIndex));

      // 6. Player 2 cannot hover the now-occupied CellZero, but can hover empty CellOne
      Assert.That(peer2.TrySendHoverPreview(CellZero) , Is.False);
      Assert.That(peer2.TrySendHoverPreview(CellOne) , Is.True);
      host.Poll();
      Assert.That(host.HasRemoteHoverPreview , Is.True);
      Assert.That(host.RemoteHoveredPlayerId , Is.EqualTo(ProximityGameState.Player2Id));
      Assert.That(host.RemoteHoveredCellIndex , Is.EqualTo(CellOne));
    }

    private static void PollAll(ProximityPeerSession peer1 , ProximityPeerSession peer2 , ProximityPeerSession peer3 , ProximityPeerSession peer4)
    {
      peer1.Poll();
      peer2.Poll();
      peer3.Poll();
      peer4.Poll();
    }

    private static void WarmUpJitPaths()
    {
      ProximityRollbackReconciler offlineReconciler = new();
      ProximityPeerSession offline = new(offlineReconciler);
      offline.StartOfflineMatch(TestSeed , ProximityGameState.MinPlayerCount);
      offline.TrySubmitLocalMove(CellZero , out _);
      offline.Poll();

      LoopbackTransportHub hub = new();
      ProximityRollbackReconciler hostReconciler = new();
      ProximityRollbackReconciler clientReconciler = new();
      ProximityPeerSession host = new(hostReconciler , hub.RegisterPeer(ProximityGameState.Player1Id) , ProximityGameState.Player1Id , DigestIntervalOneTick);
      ProximityPeerSession client = new(clientReconciler , hub.RegisterPeer(ProximityGameState.Player2Id) , ProximityGameState.Player1Id , DigestIntervalOneTick);

      host.StartHostMatch(TestSeed , ProximityGameState.MinPlayerCount);
      client.Poll();
      host.TrySendHoverPreview(CellTwo);
      client.Poll();
      host.TryClearHoverPreview();
      client.Poll();
      host.TrySubmitLocalMove(CellZero , out _);
      client.Poll();
      host.Poll();

      ProximityGameState corrupted = clientReconciler.CurrentState;
      corrupted.Values[CellZero] = CorruptedCellValue;
      clientReconciler.ApplyAuthoritativeSnapshot(in corrupted);

      host.TryBroadcastStateHashDigest(TransportDeliveryMode.Reliable);
      client.Poll();
      host.Poll();
      client.Poll();
      host.Poll();
    }
  }
}