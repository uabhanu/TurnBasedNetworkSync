namespace Tests.Editor.Transport
{
  using NUnit.Framework;
  using Runtime.Simulation;
  using Runtime.State;
  using Runtime.Transport;
  using System;

  [TestFixture]
  public sealed class WebSocketNetworkTransportTests
  {
    private const byte CellOne = 1;
    private const byte CellThree = 3;
    private const byte CellTwo = 2;
    private const byte CellZero = 0;
    private const byte CorruptedCellValue = 99;
    private const uint DigestIntervalOneTick = 1u;
    private const uint ExpectedFourDropped = 4u;
    private const uint ExpectedOneCount = 1u;
    private const uint ExpectedTickFour = 4u;
    private const uint ExpectedZeroCount = 0u;
    private const byte InvalidDeliveryModeByte = 9;
    private const string InvalidHttpUri = "https://example.com/room/ABCD";
    private const int PayloadIndexDeliveryMode = 2;
    private const int PayloadIndexZero = 0;
    private const byte SampleByteA = 0x2A;
    private const byte SampleByteB = 0x7F;
    private const byte SampleByteC = 0x55;
    private const int ShortBufferLength = 2;
    private const int SmallPayloadLength = 3;
    private const uint TestSeed = 1337u;
    private const string TestWebSocketUri = "wss://relay.local/room/ABCD";
    private const long ZeroAllocatedBytes = 0L;

    [Test]
    public void RelayFrameHeader_TryWriteAndReadRoundTrip_ValidatesAllFieldsAndRejectsInvalidFrames()
    {
      var shortBuffer = new byte[ShortBufferLength];
      var validBuffer = new byte[RelayFrameHeader.ByteSize];

      RelayFrameHeader original = new() { SenderPeerId = ProximityGameState.Player2Id , TargetPeerId = ProximityGameState.Player4Id , DeliveryMode = TransportDeliveryMode.Reliable };

      Assert.That(original.TryWriteTo(shortBuffer) , Is.False);
      Assert.That(RelayFrameHeader.TryReadFrom(shortBuffer , out _) , Is.False);
      Assert.That(original.TryWriteTo(validBuffer) , Is.True);
      Assert.That(RelayFrameHeader.TryReadFrom(validBuffer , out RelayFrameHeader decoded) , Is.True);
      Assert.That(decoded , Is.EqualTo(original));

      validBuffer[PayloadIndexDeliveryMode] = InvalidDeliveryModeByte;
      Assert.That(RelayFrameHeader.TryReadFrom(validBuffer , out _) , Is.False);
    }

    [Test]
    public void TrySendAndTryReceive_UnicastBinaryFrame_PreservesPayloadAndSender_WithZeroHeapAllocations()
    {
      WarmUpJitPaths();

      InMemoryWebSocketRelayHub hub = new();
      using WebSocketNetworkTransport peer1 = new(hub.RegisterClient(ProximityGameState.Player1Id , WebSocketNetworkTransport.DefaultMaxFrameSize) , ProximityGameState.Player1Id);
      using WebSocketNetworkTransport peer2 = new(hub.RegisterClient(ProximityGameState.Player2Id , WebSocketNetworkTransport.DefaultMaxFrameSize) , ProximityGameState.Player2Id);

      Assert.That(peer1.TryConnect(TestWebSocketUri) , Is.True);
      Assert.That(peer2.TryConnect(TestWebSocketUri) , Is.True);

      byte[] sendPayload = { SampleByteA , SampleByteB , SampleByteC };
      var receiveBuffer = new byte[ProximityPacketCodec.MaxPacketSize];

      long allocatedBefore = GC.GetAllocatedBytesForCurrentThread();

      bool sent = peer1.TrySend(ProximityGameState.Player2Id , sendPayload , TransportDeliveryMode.Reliable);
      peer2.Poll();
      bool received = peer2.TryReceive(receiveBuffer , out byte senderPeerId , out int bytesReceived);

      long allocatedBytes = GC.GetAllocatedBytesForCurrentThread() - allocatedBefore;

      Assert.That(allocatedBytes , Is.EqualTo(ZeroAllocatedBytes));
      Assert.That(sent , Is.True);
      Assert.That(received , Is.True);
      Assert.That(senderPeerId , Is.EqualTo(ProximityGameState.Player1Id));
      Assert.That(bytesReceived , Is.EqualTo(SmallPayloadLength));
      Assert.That(receiveBuffer[PayloadIndexZero] , Is.EqualTo(SampleByteA));
      Assert.That(peer1.SentFrameCount , Is.EqualTo(ExpectedOneCount));
      Assert.That(peer2.ReceivedFrameCount , Is.EqualTo(ExpectedOneCount));
    }

    [Test]
    public void TryBroadcast_DeliversToAllConnectedPeersExcludingSender_WithZeroHeapAllocations()
    {
      WarmUpJitPaths();

      InMemoryWebSocketRelayHub hub = new();
      using WebSocketNetworkTransport peer1 = new(hub.RegisterClient(ProximityGameState.Player1Id , WebSocketNetworkTransport.DefaultMaxFrameSize) , ProximityGameState.Player1Id);
      using WebSocketNetworkTransport peer2 = new(hub.RegisterClient(ProximityGameState.Player2Id , WebSocketNetworkTransport.DefaultMaxFrameSize) , ProximityGameState.Player2Id);
      using WebSocketNetworkTransport peer3 = new(hub.RegisterClient(ProximityGameState.Player3Id , WebSocketNetworkTransport.DefaultMaxFrameSize) , ProximityGameState.Player3Id);

      peer1.TryConnect(TestWebSocketUri);
      peer2.TryConnect(TestWebSocketUri);
      peer3.TryConnect(TestWebSocketUri);

      byte[] sendPayload = { SampleByteA , SampleByteB , SampleByteC };
      var rxPeer1 = new byte[ProximityPacketCodec.MaxPacketSize];
      var rxPeer2 = new byte[ProximityPacketCodec.MaxPacketSize];
      var rxPeer3 = new byte[ProximityPacketCodec.MaxPacketSize];

      long allocatedBefore = GC.GetAllocatedBytesForCurrentThread();

      bool broadcastSent = peer1.TryBroadcast(sendPayload , TransportDeliveryMode.Unreliable);
      bool peer1Received = peer1.TryReceive(rxPeer1 , out _ , out _);
      bool peer2Received = peer2.TryReceive(rxPeer2 , out byte sender2 , out int bytes2);
      bool peer3Received = peer3.TryReceive(rxPeer3 , out byte sender3 , out int bytes3);

      long allocatedBytes = GC.GetAllocatedBytesForCurrentThread() - allocatedBefore;

      Assert.That(allocatedBytes , Is.EqualTo(ZeroAllocatedBytes));
      Assert.That(broadcastSent , Is.True);
      Assert.That(peer1Received , Is.False);
      Assert.That(peer2Received , Is.True);
      Assert.That(peer3Received , Is.True);
      Assert.That(sender2 , Is.EqualTo(ProximityGameState.Player1Id));
      Assert.That(sender3 , Is.EqualTo(ProximityGameState.Player1Id));
      Assert.That(bytes2 , Is.EqualTo(SmallPayloadLength));
      Assert.That(bytes3 , Is.EqualTo(SmallPayloadLength));
    }

    [Test]
    public void TryReceive_DropsMalformedSelfEchoAndMisroutedFrames_WithoutBreakingNextValidFrame()
    {
      InMemoryWebSocketRelayHub hub = new();
      using WebSocketNetworkTransport peer1 = new(hub.RegisterClient(ProximityGameState.Player1Id , WebSocketNetworkTransport.DefaultMaxFrameSize) , ProximityGameState.Player1Id);
      using WebSocketNetworkTransport peer2 = new(hub.RegisterClient(ProximityGameState.Player2Id , WebSocketNetworkTransport.DefaultMaxFrameSize) , ProximityGameState.Player2Id);

      peer1.TryConnect(TestWebSocketUri);
      peer2.TryConnect(TestWebSocketUri);

      // 1. Header-only (empty payload)
      byte[] headerOnly = { ProximityGameState.Player1Id , ProximityGameState.Player2Id , (byte)TransportDeliveryMode.Reliable };
      // 2. Invalid delivery mode
      byte[] badDeliveryMode = { ProximityGameState.Player1Id , ProximityGameState.Player2Id , InvalidDeliveryModeByte , SampleByteA };
      // 3. Self-echo (sender == peer2)
      byte[] selfEcho = { ProximityGameState.Player2Id , RelayFrameHeader.BroadcastTargetPeerId , (byte)TransportDeliveryMode.Reliable , SampleByteA };
      // 4. Misrouted unicast (target == peer3, delivered to peer2)
      byte[] misrouted = { ProximityGameState.Player1Id , ProximityGameState.Player3Id , (byte)TransportDeliveryMode.Reliable , SampleByteA };

      Assert.That(hub.TryInjectRawFrame(ProximityGameState.Player2Id , headerOnly) , Is.True);
      Assert.That(hub.TryInjectRawFrame(ProximityGameState.Player2Id , badDeliveryMode) , Is.True);
      Assert.That(hub.TryInjectRawFrame(ProximityGameState.Player2Id , selfEcho) , Is.True);
      Assert.That(hub.TryInjectRawFrame(ProximityGameState.Player2Id , misrouted) , Is.True);

      byte[] validPayload = { SampleByteA , SampleByteB , SampleByteC };
      Assert.That(peer1.TrySend(ProximityGameState.Player2Id , validPayload , TransportDeliveryMode.Reliable) , Is.True);

      var receiveBuffer = new byte[ProximityPacketCodec.MaxPacketSize];
      bool received = peer2.TryReceive(receiveBuffer , out byte senderPeerId , out int bytesReceived);

      Assert.That(received , Is.True);
      Assert.That(senderPeerId , Is.EqualTo(ProximityGameState.Player1Id));
      Assert.That(bytesReceived , Is.EqualTo(SmallPayloadLength));
      Assert.That(peer2.DroppedFrameCount , Is.EqualTo(ExpectedFourDropped));
      Assert.That(peer2.ReceivedFrameCount , Is.EqualTo(ExpectedOneCount));
    }

    [Test]
    public void FourPeerProximitySession_OverWebSocketTransport_ConvergesAndRecoversFromDesync_WithZeroHeapAllocations()
    {
      WarmUpJitPaths();

      InMemoryWebSocketRelayHub hub = new();
      using WebSocketNetworkTransport t1 = new(hub.RegisterClient(ProximityGameState.Player1Id , WebSocketNetworkTransport.DefaultMaxFrameSize) , ProximityGameState.Player1Id);
      using WebSocketNetworkTransport t2 = new(hub.RegisterClient(ProximityGameState.Player2Id , WebSocketNetworkTransport.DefaultMaxFrameSize) , ProximityGameState.Player2Id);
      using WebSocketNetworkTransport t3 = new(hub.RegisterClient(ProximityGameState.Player3Id , WebSocketNetworkTransport.DefaultMaxFrameSize) , ProximityGameState.Player3Id);
      using WebSocketNetworkTransport t4 = new(hub.RegisterClient(ProximityGameState.Player4Id , WebSocketNetworkTransport.DefaultMaxFrameSize) , ProximityGameState.Player4Id);

      t1.TryConnect(TestWebSocketUri);
      t2.TryConnect(TestWebSocketUri);
      t3.TryConnect(TestWebSocketUri);
      t4.TryConnect(TestWebSocketUri);

      ProximityRollbackReconciler hostReconciler = new();
      ProximityRollbackReconciler peer2Reconciler = new();
      ProximityPeerSession peer1 = new(hostReconciler , t1 , ProximityGameState.Player1Id , DigestIntervalOneTick);
      ProximityPeerSession peer2 = new(peer2Reconciler , t2 , ProximityGameState.Player1Id , DigestIntervalOneTick);
      ProximityPeerSession peer3 = new(new ProximityRollbackReconciler() , t3 , ProximityGameState.Player1Id , DigestIntervalOneTick);
      ProximityPeerSession peer4 = new(new ProximityRollbackReconciler() , t4 , ProximityGameState.Player1Id , DigestIntervalOneTick);

      long allocatedBefore = GC.GetAllocatedBytesForCurrentThread();

      peer1.StartHostMatch(TestSeed , ProximityGameState.MaxPlayerCount);
      PollAll(peer1 , peer2 , peer3 , peer4);

      peer1.TrySubmitLocalMove(CellZero , out _);
      PollAll(peer1 , peer2 , peer3 , peer4);

      peer2.TrySubmitLocalMove(CellOne , out _);
      PollAll(peer1 , peer2 , peer3 , peer4);

      peer3.TrySubmitLocalMove(CellTwo , out _);
      PollAll(peer1 , peer2 , peer3 , peer4);

      peer4.TrySubmitLocalMove(CellThree , out _);
      PollAll(peer1 , peer2 , peer3 , peer4);
      PollAll(peer1 , peer2 , peer3 , peer4);

      // Force desync on peer 2 and recover via authoritative SnapshotResyncPacket over WebSocket transport
      ProximityGameState corrupted = peer2Reconciler.CurrentState;
      corrupted.Values[CellZero] = CorruptedCellValue;
      peer2Reconciler.ApplyAuthoritativeSnapshot(in corrupted);

      peer2.TryBroadcastStateHashDigest(TransportDeliveryMode.Reliable);
      PollAll(peer1 , peer2 , peer3 , peer4);
      PollAll(peer1 , peer2 , peer3 , peer4);
      PollAll(peer1 , peer2 , peer3 , peer4);

      ulong expectedHash = peer1.CurrentStateHash;
      long allocatedBytes = GC.GetAllocatedBytesForCurrentThread() - allocatedBefore;

      Assert.That(allocatedBytes , Is.EqualTo(ZeroAllocatedBytes));
      Assert.That(peer1.CurrentState.SimulationTick , Is.EqualTo(ExpectedTickFour));
      Assert.That(peer2.CurrentStateHash , Is.EqualTo(expectedHash));
      Assert.That(peer3.CurrentStateHash , Is.EqualTo(expectedHash));
      Assert.That(peer4.CurrentStateHash , Is.EqualTo(expectedHash));
      Assert.That(peer1.Metrics.SnapshotsSent , Is.EqualTo(ExpectedOneCount));
      Assert.That(peer2.Metrics.SnapshotsApplied , Is.EqualTo(ExpectedOneCount));
      Assert.That(peer1.Metrics.Status , Is.EqualTo(SessionSyncStatus.Synchronised));
      Assert.That(peer2.Metrics.Status , Is.EqualTo(SessionSyncStatus.Synchronised));
      Assert.That(peer3.Metrics.Status , Is.EqualTo(SessionSyncStatus.Synchronised));
      Assert.That(peer4.Metrics.Status , Is.EqualTo(SessionSyncStatus.Synchronised));
      Assert.That(peer1.Metrics.DesyncCount , Is.EqualTo(ExpectedOneCount));
      Assert.That(peer3.Metrics.DesyncCount , Is.EqualTo(ExpectedOneCount));
      Assert.That(peer3.Metrics.LastDesyncPeerId , Is.EqualTo(ProximityGameState.Player2Id));
      Assert.That(peer3.Metrics.SnapshotsApplied , Is.EqualTo(ExpectedZeroCount));
      Assert.That(peer4.Metrics.DesyncCount , Is.EqualTo(ExpectedOneCount));
      Assert.That(peer4.Metrics.LastDesyncPeerId , Is.EqualTo(ProximityGameState.Player2Id));
      Assert.That(peer4.Metrics.SnapshotsApplied , Is.EqualTo(ExpectedZeroCount));
    }

    [Test]
    public void ManagedWebSocketClient_AndFactory_ValidateUriContractsAndSafeOfflineLifecycle()
    {
      using IWebSocketClient client = WebSocketClientFactory.Create();
      using WebSocketNetworkTransport transport = new(client , ProximityGameState.Player1Id);

      Assert.That(client.State , Is.EqualTo(WebSocketConnectionState.Disconnected));
      Assert.That(transport.IsConnected , Is.False);
      Assert.That(transport.TryConnect(null) , Is.False);
      Assert.That(transport.TryConnect(string.Empty) , Is.False);
      Assert.That(transport.TryConnect(InvalidHttpUri) , Is.False);

      byte[] payload = { SampleByteA , SampleByteB , SampleByteC };
      var receiveBuffer = new byte[ProximityPacketCodec.MaxPacketSize];

      Assert.That(transport.TrySend(ProximityGameState.Player2Id , payload , TransportDeliveryMode.Reliable) , Is.False);
      Assert.That(transport.TryBroadcast(payload , TransportDeliveryMode.Unreliable) , Is.False);
      Assert.That(transport.TryReceive(receiveBuffer , out _ , out _) , Is.False);

      transport.Poll();
      transport.Disconnect();

      Assert.That(transport.ConnectionState , Is.EqualTo(WebSocketConnectionState.Disconnected));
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
      InMemoryWebSocketRelayHub hub = new();
      using WebSocketNetworkTransport t1 = new(hub.RegisterClient(ProximityGameState.Player1Id , WebSocketNetworkTransport.DefaultMaxFrameSize) , ProximityGameState.Player1Id);
      using WebSocketNetworkTransport t2 = new(hub.RegisterClient(ProximityGameState.Player2Id , WebSocketNetworkTransport.DefaultMaxFrameSize) , ProximityGameState.Player2Id);

      t1.TryConnect(TestWebSocketUri);
      t2.TryConnect(TestWebSocketUri);

      byte[] payload = { SampleByteA , SampleByteB , SampleByteC };
      var rx = new byte[ProximityPacketCodec.MaxPacketSize];
      t1.TrySend(ProximityGameState.Player2Id , payload , TransportDeliveryMode.Reliable);
      t2.TryReceive(rx , out _ , out _);
      t1.TryBroadcast(payload , TransportDeliveryMode.Unreliable);
      t2.TryReceive(rx , out _ , out _);

      ProximityRollbackReconciler hostReconciler = new();
      ProximityRollbackReconciler clientReconciler = new();
      ProximityPeerSession host = new(hostReconciler , t1 , ProximityGameState.Player1Id , DigestIntervalOneTick);
      ProximityPeerSession client = new(clientReconciler , t2 , ProximityGameState.Player1Id , DigestIntervalOneTick);

      host.StartHostMatch(TestSeed , ProximityGameState.MinPlayerCount);
      client.Poll();
      host.TrySubmitLocalMove(CellZero , out _);
      client.Poll();
      host.Poll();

      ProximityGameState corrupted = clientReconciler.CurrentState;
      corrupted.Values[CellZero] = CorruptedCellValue;
      clientReconciler.ApplyAuthoritativeSnapshot(in corrupted);

      client.TryBroadcastStateHashDigest(TransportDeliveryMode.Reliable);
      host.Poll();
      client.Poll();
      host.Poll();
    }
  }
}