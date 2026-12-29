namespace Tests.Editor.Transport
{
  using Runtime.Transport;
  using System;

  internal sealed class FakeWebSocketClient : IWebSocketClient
  {
    private const int MinQueueCapacity = 1;
    private const int QueueStep = 1;
    private const string SecureWebSocketScheme = "wss";
    private const string WebSocketScheme = "ws";
    private const int ZeroBytes = 0;
    private const int ZeroCount = 0;
    private const int ZeroOffset = 0;

    private readonly InMemoryWebSocketRelayHub _hub;
    private readonly int[] _inboundLengths;
    private readonly byte[] _inboundStorage;
    private readonly int _maxMessageSize;
    private readonly byte _peerId;
    private readonly int _queueCapacity;

    private int _inboundCount;
    private int _inboundHead;
    private int _inboundTail;
    private WebSocketConnectionState _state;

    public const int DefaultQueueCapacity = 64;

    public WebSocketConnectionState State => _state;
    public bool IsConnected => _state == WebSocketConnectionState.Connected;
    public int MaxMessageSize => _maxMessageSize;
    public byte PeerId => _peerId;

    public FakeWebSocketClient(InMemoryWebSocketRelayHub hub , byte peerId , int maxMessageSize , int queueCapacity = DefaultQueueCapacity)
    {
      _hub = hub ?? throw new ArgumentNullException(nameof(hub));
      _peerId = peerId;
      _maxMessageSize = maxMessageSize;
      _queueCapacity = queueCapacity < MinQueueCapacity ? DefaultQueueCapacity : queueCapacity;
      _inboundStorage = new byte[_queueCapacity * _maxMessageSize];
      _inboundLengths = new int[_queueCapacity];
      _state = WebSocketConnectionState.Disconnected;
    }

    public bool TryConnect(string uri)
    {
      if(string.IsNullOrWhiteSpace(uri) || !Uri.TryCreate(uri , UriKind.Absolute , out Uri parsedUri)) { return false; }

      bool validScheme = string.Equals(parsedUri.Scheme , WebSocketScheme , StringComparison.OrdinalIgnoreCase) || string.Equals(parsedUri.Scheme , SecureWebSocketScheme , StringComparison.OrdinalIgnoreCase);
      if(!validScheme) { return false; }

      _state = WebSocketConnectionState.Connected;
      return true;
    }

    public void Close()
    {
      _state = WebSocketConnectionState.Disconnected;
      _inboundHead = ZeroOffset;
      _inboundTail = ZeroOffset;
      _inboundCount = ZeroCount;
    }

    public bool TrySendBinary(ReadOnlySpan<byte> payload)
    {
      if(!IsConnected || payload.IsEmpty || payload.Length > _maxMessageSize) { return false; }

      return _hub.TryRouteRawFrame(_peerId , payload);
    }

    public bool TryReceiveBinary(Span<byte> destinationBuffer , out int bytesReceived)
    {
      bytesReceived = ZeroBytes;

      if(!IsConnected || _inboundCount == ZeroCount) { return false; }

      int payloadLength = _inboundLengths[_inboundHead];
      if(destinationBuffer.Length < payloadLength) { return false; }

      int storageOffset = _inboundHead * _maxMessageSize;
      new ReadOnlySpan<byte>(_inboundStorage , storageOffset , payloadLength).CopyTo(destinationBuffer);

      _inboundHead = (_inboundHead + QueueStep) % _queueCapacity;
      _inboundCount -= QueueStep;
      bytesReceived = payloadLength;
      return true;
    }

    public void Poll() {}

    public void Dispose() => Close();

    internal bool TryEnqueueInbound(ReadOnlySpan<byte> rawFrame)
    {
      if(!IsConnected || _inboundCount >= _queueCapacity || rawFrame.IsEmpty || rawFrame.Length > _maxMessageSize) { return false; }

      int storageOffset = _inboundTail * _maxMessageSize;
      rawFrame.CopyTo(new Span<byte>(_inboundStorage , storageOffset , rawFrame.Length));
      _inboundLengths[_inboundTail] = rawFrame.Length;

      _inboundTail = (_inboundTail + QueueStep) % _queueCapacity;
      _inboundCount += QueueStep;
      return true;
    }
  }
}