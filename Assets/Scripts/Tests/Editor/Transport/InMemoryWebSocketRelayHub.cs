namespace Tests.Editor.Transport
{
  using Runtime.State;
  using Runtime.Transport;
  using System;

  internal sealed class InMemoryWebSocketRelayHub
  {
    private const byte PeerIdIndexOffset = 1;
    private const int StartIndex = 0;

    private readonly FakeWebSocketClient[] _clients;

    public InMemoryWebSocketRelayHub() { _clients = new FakeWebSocketClient[ProximityGameState.MaxPlayerCount]; }

    public FakeWebSocketClient RegisterClient(byte peerId , int maxMessageSize , int queueCapacity = FakeWebSocketClient.DefaultQueueCapacity)
    {
      if(peerId < ProximityGameState.Player1Id || peerId > ProximityGameState.MaxPlayerCount) { throw new ArgumentOutOfRangeException(nameof(peerId)); }

      FakeWebSocketClient client = new(this , peerId , maxMessageSize , queueCapacity);
      _clients[peerId - PeerIdIndexOffset] = client;
      return client;
    }

    public bool TryInjectRawFrame(byte targetPeerId , ReadOnlySpan<byte> rawFrame)
    {
      if(targetPeerId < ProximityGameState.Player1Id || targetPeerId > ProximityGameState.MaxPlayerCount) { return false; }

      FakeWebSocketClient target = _clients[targetPeerId - PeerIdIndexOffset];
      return target != null && target.IsConnected && target.TryEnqueueInbound(rawFrame);
    }

    internal bool TryRouteRawFrame(byte senderPeerId , ReadOnlySpan<byte> rawFrame)
    {
      if(!RelayFrameHeader.TryReadFrom(rawFrame , out RelayFrameHeader header)) { return false; }

      if(header.TargetPeerId == RelayFrameHeader.BroadcastTargetPeerId)
      {
        bool deliveredToAny = false;
        bool allSucceeded = true;

        for(int i = StartIndex ; i < _clients.Length ; i++)
        {
          FakeWebSocketClient target = _clients[i];
          if(target == null || !target.IsConnected || target.PeerId == senderPeerId) { continue; }

          bool enqueued = target.TryEnqueueInbound(rawFrame);
          deliveredToAny = deliveredToAny || enqueued;
          allSucceeded = allSucceeded && enqueued;
        }

        return deliveredToAny && allSucceeded;
      }

      if(header.TargetPeerId < ProximityGameState.Player1Id || header.TargetPeerId > ProximityGameState.MaxPlayerCount) { return false; }

      FakeWebSocketClient unicastTarget = _clients[header.TargetPeerId - PeerIdIndexOffset];
      return unicastTarget != null && unicastTarget.IsConnected && unicastTarget.TryEnqueueInbound(rawFrame);
    }
  }
}