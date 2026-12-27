namespace Runtime.Transport
{
  using State;
  using System;

  public sealed class LoopbackTransportHub
  {
    private const byte PeerIdIndexOffset = 1;
    private const int StartIndex = 0;

    private readonly LoopbackNetworkTransport[] _endpoints;

    public LoopbackTransportHub() { _endpoints = new LoopbackNetworkTransport[ProximityGameState.MaxPlayerCount]; }

    public LoopbackNetworkTransport RegisterPeer(byte peerId , int queueCapacity = LoopbackNetworkTransport.DefaultQueueCapacity)
    {
      if(peerId < ProximityGameState.Player1Id || peerId > ProximityGameState.MaxPlayerCount) { throw new ArgumentOutOfRangeException(nameof(peerId)); }

      LoopbackNetworkTransport endpoint = new(this , peerId , queueCapacity);
      _endpoints[peerId - PeerIdIndexOffset] = endpoint;
      return endpoint;
    }

    public void Clear()
    {
      for(int i = StartIndex ; i < _endpoints.Length ; i++) { _endpoints[i] = null; }
    }

    internal bool TryRouteUnicast(byte senderPeerId , byte targetPeerId , ReadOnlySpan<byte> payload)
    {
      if(targetPeerId < ProximityGameState.Player1Id || targetPeerId > ProximityGameState.MaxPlayerCount) { return false; }

      LoopbackNetworkTransport targetEndpoint = _endpoints[targetPeerId - PeerIdIndexOffset];
      if(targetEndpoint == null || !targetEndpoint.IsConnected) { return false; }

      return targetEndpoint.TryEnqueueIncoming(senderPeerId , payload);
    }

    internal bool TryRouteBroadcast(byte senderPeerId , ReadOnlySpan<byte> payload)
    {
      bool deliveredToAny = false;
      bool allSucceeded = true;

      for(int i = StartIndex ; i < _endpoints.Length ; i++)
      {
        LoopbackNetworkTransport targetEndpoint = _endpoints[i];
        if(targetEndpoint == null || !targetEndpoint.IsConnected || targetEndpoint.LocalPeerId == senderPeerId) { continue; }

        bool enqueued = targetEndpoint.TryEnqueueIncoming(senderPeerId , payload);
        deliveredToAny = deliveredToAny || enqueued;
        allSucceeded = allSucceeded && enqueued;
      }

      return deliveredToAny && allSucceeded;
    }
  }
}