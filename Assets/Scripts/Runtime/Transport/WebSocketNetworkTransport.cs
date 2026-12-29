namespace Runtime.Transport
{
  using State;
  using System;

  public sealed class WebSocketNetworkTransport : INetworkTransport , IDisposable
  {
    private const uint CounterIncrement = 1u;
    private const int MaxDrainAttemptsPerReceive = 64;
    private const int ZeroAttempt = 0;
    private const int ZeroBytes = 0;
    private const int ZeroOffset = 0;
    private const byte ZeroPeerId = 0;

    private readonly byte[] _inboundFrameBuffer;
    private readonly byte _localPeerId;
    private readonly int _maxFrameSize;
    private readonly int _maxPacketSize;
    private readonly byte[] _outboundFrameBuffer;
    private readonly IWebSocketClient _socketClient;

    private uint _droppedFrameCount;
    private uint _receivedFrameCount;
    private uint _sentFrameCount;

    public const int DefaultQueueCapacity = 64;

    public static readonly int DefaultMaxFrameSize = RelayFrameHeader.ByteSize + ProximityPacketCodec.MaxPacketSize;

    public bool IsConnected => _socketClient.IsConnected;
    public WebSocketConnectionState ConnectionState => _socketClient.State;
    public byte LocalPeerId => _localPeerId;
    public int MaxPacketSize => _maxPacketSize;
    public uint SentFrameCount => _sentFrameCount;
    public uint ReceivedFrameCount => _receivedFrameCount;
    public uint DroppedFrameCount => _droppedFrameCount;

    public WebSocketNetworkTransport(IWebSocketClient socketClient , byte localPeerId)
    {
      _socketClient = socketClient ?? throw new ArgumentNullException(nameof(socketClient));

      if(localPeerId < ProximityGameState.Player1Id || localPeerId > ProximityGameState.MaxPlayerCount) { throw new ArgumentOutOfRangeException(nameof(localPeerId)); }

      _localPeerId = localPeerId;
      _maxPacketSize = ProximityPacketCodec.MaxPacketSize;
      _maxFrameSize = RelayFrameHeader.ByteSize + _maxPacketSize;

      if(_socketClient.MaxMessageSize < _maxFrameSize) { throw new ArgumentOutOfRangeException(nameof(socketClient)); }

      _outboundFrameBuffer = new byte[_maxFrameSize];
      _inboundFrameBuffer = new byte[_maxFrameSize];
    }

    public bool TryConnect(string uri) => _socketClient.TryConnect(uri);

    public void Disconnect() => _socketClient.Close();

    public bool TrySend(byte targetPeerId , ReadOnlySpan<byte> payload , TransportDeliveryMode deliveryMode)
    {
      if(!IsConnected || payload.IsEmpty || payload.Length > _maxPacketSize) { return false; }

      if(targetPeerId < ProximityGameState.Player1Id || targetPeerId > ProximityGameState.MaxPlayerCount || targetPeerId == _localPeerId) { return false; }

      return TrySendFramed(targetPeerId , payload , deliveryMode);
    }

    public bool TryBroadcast(ReadOnlySpan<byte> payload , TransportDeliveryMode deliveryMode)
    {
      if(!IsConnected || payload.IsEmpty || payload.Length > _maxPacketSize) { return false; }

      return TrySendFramed(RelayFrameHeader.BroadcastTargetPeerId , payload , deliveryMode);
    }

    public bool TryReceive(Span<byte> destinationBuffer , out byte senderPeerId , out int bytesReceived)
    {
      senderPeerId = ZeroPeerId;
      bytesReceived = ZeroBytes;

      if(!IsConnected) { return false; }

      for(int attempt = ZeroAttempt ; attempt < MaxDrainAttemptsPerReceive ; attempt++)
      {
        if(!_socketClient.TryReceiveBinary(_inboundFrameBuffer , out int rawBytes)) { return false; }

        if(rawBytes <= RelayFrameHeader.ByteSize)
        {
          _droppedFrameCount += CounterIncrement;
          continue;
        }

        ReadOnlySpan<byte> rawFrame = new(_inboundFrameBuffer , ZeroOffset , rawBytes);
        if(!RelayFrameHeader.TryReadFrom(rawFrame , out RelayFrameHeader header))
        {
          _droppedFrameCount += CounterIncrement;
          continue;
        }

        bool validSender = header.SenderPeerId >= ProximityGameState.Player1Id && header.SenderPeerId <= ProximityGameState.MaxPlayerCount && header.SenderPeerId != _localPeerId;
        bool validTarget = header.TargetPeerId == RelayFrameHeader.BroadcastTargetPeerId || header.TargetPeerId == _localPeerId;
        int payloadLength = rawBytes - RelayFrameHeader.ByteSize;

        if(!validSender || !validTarget || payloadLength > destinationBuffer.Length)
        {
          _droppedFrameCount += CounterIncrement;
          continue;
        }

        rawFrame.Slice(RelayFrameHeader.ByteSize , payloadLength).CopyTo(destinationBuffer);
        senderPeerId = header.SenderPeerId;
        bytesReceived = payloadLength;
        _receivedFrameCount += CounterIncrement;
        return true;
      }

      return false;
    }

    public void Poll() => _socketClient.Poll();

    public void Dispose() => _socketClient.Dispose();

    private bool TrySendFramed(byte targetPeerId , ReadOnlySpan<byte> payload , TransportDeliveryMode deliveryMode)
    {
      RelayFrameHeader header = new() { SenderPeerId = _localPeerId , TargetPeerId = targetPeerId , DeliveryMode = deliveryMode };

      if(!header.TryWriteTo(_outboundFrameBuffer)) { return false; }

      payload.CopyTo(new Span<byte>(_outboundFrameBuffer , RelayFrameHeader.ByteSize , payload.Length));

      int totalLength = RelayFrameHeader.ByteSize + payload.Length;
      bool sent = _socketClient.TrySendBinary(new ReadOnlySpan<byte>(_outboundFrameBuffer , ZeroOffset , totalLength));
      if(sent) { _sentFrameCount += CounterIncrement; }

      return sent;
    }
  }
}