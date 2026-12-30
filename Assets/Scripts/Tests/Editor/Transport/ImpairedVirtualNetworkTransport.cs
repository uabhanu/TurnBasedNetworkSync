namespace Tests.Editor.Transport
{
  using Runtime.Transport;
  using System;

  internal sealed class ImpairedVirtualNetworkTransport : INetworkTransport
  {
    private const int MinQueueCapacity = 1;
    private const int QueueStep = 1;
    private const int ZeroBytes = 0;
    private const int ZeroCount = 0;
    private const int ZeroOffset = 0;
    private const byte ZeroPeerId = 0;

    private readonly ImpairedVirtualTransportHub _hub;
    private readonly byte _localPeerId;
    private readonly int _maxPacketSize;
    private readonly int[] _packetLengths;
    private readonly int _queueCapacity;
    private readonly byte[] _queueStorage;
    private readonly byte[] _senderIds;

    private int _count;
    private int _head;
    private bool _isConnected;
    private int _tail;

    public const int DefaultQueueCapacity = 128;

    public bool IsConnected => _isConnected;
    public byte LocalPeerId => _localPeerId;
    public int MaxPacketSize => _maxPacketSize;

    public ImpairedVirtualNetworkTransport(ImpairedVirtualTransportHub hub , byte localPeerId , int maxPacketSize , int queueCapacity = DefaultQueueCapacity)
    {
      _hub = hub ?? throw new ArgumentNullException(nameof(hub));
      _localPeerId = localPeerId;
      _maxPacketSize = maxPacketSize;
      _queueCapacity = queueCapacity < MinQueueCapacity ? DefaultQueueCapacity : queueCapacity;
      _queueStorage = new byte[_queueCapacity * _maxPacketSize];
      _packetLengths = new int[_queueCapacity];
      _senderIds = new byte[_queueCapacity];
      _isConnected = true;
    }

    public void SetConnected(bool isConnected)
    {
      _isConnected = isConnected;
      if(!isConnected) { ClearInbound(); }
    }

    public bool TrySend(byte targetPeerId , ReadOnlySpan<byte> payload , TransportDeliveryMode deliveryMode)
    {
      if(!_isConnected || payload.IsEmpty || payload.Length > _maxPacketSize) { return false; }

      return _hub.TryRouteUnicast(_localPeerId , targetPeerId , payload , deliveryMode);
    }

    public bool TryBroadcast(ReadOnlySpan<byte> payload , TransportDeliveryMode deliveryMode)
    {
      if(!_isConnected || payload.IsEmpty || payload.Length > _maxPacketSize) { return false; }

      return _hub.TryRouteBroadcast(_localPeerId , payload , deliveryMode);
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

      _head = (_head + QueueStep) % _queueCapacity;
      _count -= QueueStep;
      return true;
    }

    public void Poll() {}

    internal bool TryEnqueueInbound(byte senderPeerId , ReadOnlySpan<byte> payload)
    {
      if(!_isConnected || _count >= _queueCapacity || payload.IsEmpty || payload.Length > _maxPacketSize) { return false; }

      int storageOffset = _tail * _maxPacketSize;
      payload.CopyTo(new Span<byte>(_queueStorage , storageOffset , payload.Length));
      _packetLengths[_tail] = payload.Length;
      _senderIds[_tail] = senderPeerId;

      _tail = (_tail + QueueStep) % _queueCapacity;
      _count += QueueStep;
      return true;
    }

    private void ClearInbound()
    {
      _head = ZeroOffset;
      _tail = ZeroOffset;
      _count = ZeroCount;
    }
  }
}