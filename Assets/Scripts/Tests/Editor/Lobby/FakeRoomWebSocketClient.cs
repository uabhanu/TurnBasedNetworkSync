namespace Tests.Editor.Lobby
{
  using Runtime.Transport;
  using System;

  internal sealed class FakeRoomWebSocketClient : IWebSocketClient
  {
    private const int InvalidRoomSlot = -1;
    private const int MinQueueCapacity = 1;
    private const int QueueStep = 1;
    private const byte UnassignedSeatId = 0;
    private const int ZeroBytes = 0;
    private const int ZeroCount = 0;
    private const int ZeroOffset = 0;

    private readonly InMemoryRoomRelayHub _hub;
    private readonly int[] _inboundLengths;
    private readonly byte[] _inboundStorage;
    private readonly int _maxMessageSize;
    private readonly int _queueCapacity;

    private byte _assignedSeatId;
    private int _inboundCount;
    private int _inboundHead;
    private int _inboundTail;
    private bool _isReady;
    private int _roomSlotIndex;
    private WebSocketConnectionState _state;

    public const int DefaultQueueCapacity = 64;

    public WebSocketConnectionState State => _state;
    public bool IsConnected => _state == WebSocketConnectionState.Connected;
    public int MaxMessageSize => _maxMessageSize;
    internal int RoomSlotIndex => _roomSlotIndex;
    internal byte AssignedSeatId{get => _assignedSeatId; set => _assignedSeatId = value;}
    internal bool IsReady{get => _isReady; set => _isReady = value;}

    public FakeRoomWebSocketClient(InMemoryRoomRelayHub hub , int maxMessageSize , int queueCapacity = DefaultQueueCapacity)
    {
      _hub = hub ?? throw new ArgumentNullException(nameof(hub));
      _maxMessageSize = maxMessageSize;
      _queueCapacity = queueCapacity < MinQueueCapacity ? DefaultQueueCapacity : queueCapacity;
      _inboundStorage = new byte[_queueCapacity * _maxMessageSize];
      _inboundLengths = new int[_queueCapacity];
      _roomSlotIndex = InvalidRoomSlot;
      _assignedSeatId = UnassignedSeatId;
      _state = WebSocketConnectionState.Disconnected;
    }

    public bool TryConnect(string uri)
    {
      if(!_hub.TryAttachClient(this , uri , out int roomSlotIndex)) { return false; }

      _roomSlotIndex = roomSlotIndex;
      _assignedSeatId = UnassignedSeatId;
      _isReady = false;
      _inboundHead = ZeroOffset;
      _inboundTail = ZeroOffset;
      _inboundCount = ZeroCount;
      _state = WebSocketConnectionState.Connected;
      return true;
    }

    public void Close()
    {
      if(_roomSlotIndex != InvalidRoomSlot)
      {
        int previousRoomSlot = _roomSlotIndex;
        _roomSlotIndex = InvalidRoomSlot;
        _hub.DetachClient(this , previousRoomSlot);
      }

      _assignedSeatId = UnassignedSeatId;
      _isReady = false;
      _inboundHead = ZeroOffset;
      _inboundTail = ZeroOffset;
      _inboundCount = ZeroCount;
      _state = WebSocketConnectionState.Disconnected;
    }

    public bool TrySendBinary(ReadOnlySpan<byte> payload)
    {
      if(!IsConnected || _roomSlotIndex == InvalidRoomSlot || payload.IsEmpty || payload.Length > _maxMessageSize) { return false; }

      return _hub.TryHandleClientFrame(this , _roomSlotIndex , payload);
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