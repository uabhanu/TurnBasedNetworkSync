namespace Runtime.Transport
{
  using System;

  public sealed class LoopbackNetworkTransport : INetworkTransport
  {
    private const uint CountIncrement = 1u;
    private const int MinQueueCapacity = 1;
    private const int QueueIndexStep = 1;
    private const int ZeroBytes = 0;
    private const int ZeroCount = 0;
    private const byte ZeroPeerId = 0;

    private readonly LoopbackTransportHub _hub;
    private readonly byte _localPeerId;
    private readonly int _maxPacketSize;
    private readonly int[] _packetLengths;
    private readonly int _queueCapacity;
    private readonly byte[] _queueStorage;
    private readonly byte[] _senderIds;

    private int _count;
    private int _head;
    private bool _isConnected;
    private uint _receivedPacketCount;
    private uint _sentPacketCount;
    private int _tail;

    public const int DefaultQueueCapacity = 64;

    public bool IsConnected{get => _isConnected; set => _isConnected = value;}
    public byte LocalPeerId => _localPeerId;
    public int MaxPacketSize => _maxPacketSize;
    public int PendingReceiveCount => _count;
    public uint SentPacketCount => _sentPacketCount;
    public uint ReceivedPacketCount => _receivedPacketCount;

    public LoopbackNetworkTransport(LoopbackTransportHub hub , byte localPeerId , int queueCapacity = DefaultQueueCapacity)
    {
      _hub = hub ?? throw new ArgumentNullException(nameof(hub));
      _localPeerId = localPeerId;
      _queueCapacity = queueCapacity < MinQueueCapacity ? DefaultQueueCapacity : queueCapacity;
      _maxPacketSize = ProximityPacketCodec.MaxPacketSize;
      _queueStorage = new byte[_queueCapacity * _maxPacketSize];
      _senderIds = new byte[_queueCapacity];
      _packetLengths = new int[_queueCapacity];
      _isConnected = true;
    }

    public bool TrySend(byte targetPeerId , ReadOnlySpan<byte> payload , TransportDeliveryMode deliveryMode)
    {
      if(!_isConnected || payload.IsEmpty || payload.Length > _maxPacketSize) { return false; }

      bool routed = _hub.TryRouteUnicast(_localPeerId , targetPeerId , payload);
      if(routed) { _sentPacketCount += CountIncrement; }

      return routed;
    }

    public bool TryBroadcast(ReadOnlySpan<byte> payload , TransportDeliveryMode deliveryMode)
    {
      if(!_isConnected || payload.IsEmpty || payload.Length > _maxPacketSize) { return false; }

      bool routed = _hub.TryRouteBroadcast(_localPeerId , payload);
      if(routed) { _sentPacketCount += CountIncrement; }

      return routed;
    }

    public bool TryReceive(Span<byte> destinationBuffer , out byte senderPeerId , out int bytesReceived)
    {
      senderPeerId = ZeroPeerId;
      bytesReceived = ZeroBytes;

      if(!_isConnected || _count == ZeroCount) { return false; }

      int payloadLength = _packetLengths[_head];
      if(destinationBuffer.Length < payloadLength) { return false; }

      int storageOffset = _head * _maxPacketSize;
      new ReadOnlySpan<byte>(_queueStorage , storageOffset , payloadLength).CopyTo(destinationBuffer);

      senderPeerId = _senderIds[_head];
      bytesReceived = payloadLength;

      _head = (_head + QueueIndexStep) % _queueCapacity;
      _count -= QueueIndexStep;
      _receivedPacketCount += CountIncrement;
      return true;
    }

    public void Poll() {}

    internal bool TryEnqueueIncoming(byte senderPeerId , ReadOnlySpan<byte> payload)
    {
      if(!_isConnected || _count >= _queueCapacity || payload.IsEmpty || payload.Length > _maxPacketSize) { return false; }

      int storageOffset = _tail * _maxPacketSize;
      payload.CopyTo(new Span<byte>(_queueStorage , storageOffset , payload.Length));

      _senderIds[_tail] = senderPeerId;
      _packetLengths[_tail] = payload.Length;

      _tail = (_tail + QueueIndexStep) % _queueCapacity;
      _count += QueueIndexStep;
      return true;
    }
  }
}