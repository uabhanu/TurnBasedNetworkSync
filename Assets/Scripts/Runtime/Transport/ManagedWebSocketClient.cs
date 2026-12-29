namespace Runtime.Transport
{
  using System;
  using System.Net.WebSockets;
  using System.Threading;
  using System.Threading.Tasks;

  public sealed class ManagedWebSocketClient : IWebSocketClient
  {
    private const int DiscardScratchSize = 256;
    private const int InitialSemaphoreCount = 0;
    private const int MinMessageSize = 1;
    private const int MinQueueCapacity = 1;
    private const int QueueStep = 1;
    private const string SecureWebSocketScheme = "wss";
    private const string WebSocketScheme = "ws";
    private const int ZeroBytes = 0;
    private const int ZeroCount = 0;
    private const int ZeroOffset = 0;

    private readonly byte[] _discardScratch;
    private readonly int[] _inboundLengths;
    private readonly object _inboundLock = new();
    private readonly byte[] _inboundStorage;
    private readonly object _lifecycleLock = new();
    private readonly int _maxMessageSize;
    private readonly int[] _outboundLengths;
    private readonly object _outboundLock = new();
    private readonly SemaphoreSlim _outboundSignal;
    private readonly byte[] _outboundStorage;
    private readonly int _queueCapacity;
    private readonly byte[] _socketReceiveScratch;
    private readonly byte[] _socketSendScratch;

    private CancellationTokenSource _cancellationTokenSource;
    private bool _disposed;
    private int _inboundCount;
    private int _inboundHead;
    private int _inboundTail;
    private int _outboundCount;
    private int _outboundHead;
    private int _outboundTail;
    private int _state;

    public const int DefaultQueueCapacity = 64;

    public WebSocketConnectionState State => (WebSocketConnectionState)Volatile.Read(ref _state);
    public bool IsConnected => State == WebSocketConnectionState.Connected;
    public int MaxMessageSize => _maxMessageSize;

    public ManagedWebSocketClient(int maxMessageSize , int queueCapacity = DefaultQueueCapacity)
    {
      _maxMessageSize = maxMessageSize < MinMessageSize ? ProximityPacketCodec.MaxPacketSize + RelayFrameHeader.ByteSize : maxMessageSize;
      _queueCapacity = queueCapacity < MinQueueCapacity ? DefaultQueueCapacity : queueCapacity;

      _inboundStorage = new byte[_queueCapacity * _maxMessageSize];
      _inboundLengths = new int[_queueCapacity];
      _outboundStorage = new byte[_queueCapacity * _maxMessageSize];
      _outboundLengths = new int[_queueCapacity];
      _socketReceiveScratch = new byte[_maxMessageSize];
      _socketSendScratch = new byte[_maxMessageSize];
      _discardScratch = new byte[DiscardScratchSize];
      _outboundSignal = new(InitialSemaphoreCount);
      _state = (int)WebSocketConnectionState.Disconnected;
    }

    public bool TryConnect(string uri)
    {
      if(!TryValidateWebSocketUri(uri , out Uri parsedUri)) { return false; }

      lock(_lifecycleLock)
      {
        if(_disposed) { return false; }

        WebSocketConnectionState currentState = State;
        if(currentState == WebSocketConnectionState.Connecting || currentState == WebSocketConnectionState.Connected) { return false; }

        ResetQueues();
        CancelActiveConnectionLocked();

        CancellationTokenSource cts = new();
        _cancellationTokenSource = cts;
        Volatile.Write(ref _state , (int)WebSocketConnectionState.Connecting);

        _ = RunConnectionLoopAsync(parsedUri , cts.Token);
        return true;
      }
    }

    public void Close()
    {
      lock(_lifecycleLock)
      {
        if(_disposed) { return; }

        WebSocketConnectionState currentState = State;
        if(currentState == WebSocketConnectionState.Connected || currentState == WebSocketConnectionState.Connecting) { Volatile.Write(ref _state , (int)WebSocketConnectionState.Closing); }

        CancelActiveConnectionLocked();
        ResetQueues();
        Volatile.Write(ref _state , (int)WebSocketConnectionState.Disconnected);
      }
    }

    public bool TrySendBinary(ReadOnlySpan<byte> payload)
    {
      if(_disposed || !IsConnected || payload.IsEmpty || payload.Length > _maxMessageSize) { return false; }

      lock(_outboundLock)
      {
        if(_outboundCount >= _queueCapacity) { return false; }

        int storageOffset = _outboundTail * _maxMessageSize;
        payload.CopyTo(new Span<byte>(_outboundStorage , storageOffset , payload.Length));
        _outboundLengths[_outboundTail] = payload.Length;

        _outboundTail = (_outboundTail + QueueStep) % _queueCapacity;
        _outboundCount += QueueStep;
      }

      try { _outboundSignal.Release(); }
      catch(ObjectDisposedException) { return false; }

      return true;
    }

    public bool TryReceiveBinary(Span<byte> destinationBuffer , out int bytesReceived)
    {
      bytesReceived = ZeroBytes;

      if(_disposed) { return false; }

      lock(_inboundLock)
      {
        if(_inboundCount == ZeroCount) { return false; }

        int payloadLength = _inboundLengths[_inboundHead];
        if(destinationBuffer.Length < payloadLength) { return false; }

        int storageOffset = _inboundHead * _maxMessageSize;
        new ReadOnlySpan<byte>(_inboundStorage , storageOffset , payloadLength).CopyTo(destinationBuffer);

        _inboundHead = (_inboundHead + QueueStep) % _queueCapacity;
        _inboundCount -= QueueStep;
        bytesReceived = payloadLength;
        return true;
      }
    }

    public void Poll() {}

    public void Dispose()
    {
      lock(_lifecycleLock)
      {
        if(_disposed) { return; }

        _disposed = true;
        CancelActiveConnectionLocked();
        ResetQueues();
        Volatile.Write(ref _state , (int)WebSocketConnectionState.Disconnected);
        _outboundSignal.Dispose();
      }
    }

    private static bool TryValidateWebSocketUri(string uri , out Uri parsedUri)
    {
      parsedUri = null;
      if(string.IsNullOrWhiteSpace(uri) || !Uri.TryCreate(uri , UriKind.Absolute , out Uri candidate)) { return false; }

      bool isValidScheme = string.Equals(candidate.Scheme , WebSocketScheme , StringComparison.OrdinalIgnoreCase) || string.Equals(candidate.Scheme , SecureWebSocketScheme , StringComparison.OrdinalIgnoreCase);
      if(!isValidScheme) { return false; }

      parsedUri = candidate;
      return true;
    }

    private void CancelActiveConnectionLocked()
    {
      if(_cancellationTokenSource == null) { return; }

      try { _cancellationTokenSource.Cancel(); }
      catch(ObjectDisposedException) {}

      _cancellationTokenSource.Dispose();
      _cancellationTokenSource = null;
    }

    private void ResetQueues()
    {
      lock(_inboundLock)
      {
        _inboundHead = ZeroOffset;
        _inboundTail = ZeroOffset;
        _inboundCount = ZeroCount;
      }

      lock(_outboundLock)
      {
        _outboundHead = ZeroOffset;
        _outboundTail = ZeroOffset;
        _outboundCount = ZeroCount;
      }
    }

    private async Task RunConnectionLoopAsync(Uri uri , CancellationToken token)
    {
      using ClientWebSocket socket = new();

      try
      {
        await socket.ConnectAsync(uri , token).ConfigureAwait(false);
        if(token.IsCancellationRequested) { return; }

        Volatile.Write(ref _state , (int)WebSocketConnectionState.Connected);

        Task receiveTask = ReceiveLoopAsync(socket , token);
        Task sendTask = SendLoopAsync(socket , token);
        await Task.WhenAny(receiveTask , sendTask).ConfigureAwait(false);
      }
      catch(OperationCanceledException) { Volatile.Write(ref _state , (int)WebSocketConnectionState.Disconnected); }
      catch(Exception)
      {
        if(!token.IsCancellationRequested) { Volatile.Write(ref _state , (int)WebSocketConnectionState.Faulted); }
      }
      finally
      {
        if(State != WebSocketConnectionState.Faulted) { Volatile.Write(ref _state , (int)WebSocketConnectionState.Disconnected); }
      }
    }

    private async Task SendLoopAsync(ClientWebSocket socket , CancellationToken token)
    {
      while(!token.IsCancellationRequested && socket.State == WebSocketState.Open)
      {
        await _outboundSignal.WaitAsync(token).ConfigureAwait(false);

        int payloadLength = DequeueOutboundIntoScratch();
        if(payloadLength <= ZeroBytes) { continue; }

        ArraySegment<byte> segment = new(_socketSendScratch , ZeroOffset , payloadLength);
        await socket.SendAsync(segment , WebSocketMessageType.Binary , endOfMessage : true , token).ConfigureAwait(false);
      }
    }

    private async Task ReceiveLoopAsync(ClientWebSocket socket , CancellationToken token)
    {
      while(!token.IsCancellationRequested && socket.State == WebSocketState.Open)
      {
        int totalReceived = ZeroBytes;
        bool exceededBuffer = false;
        WebSocketReceiveResult result;

        do
        {
          ArraySegment<byte> targetSegment = exceededBuffer ? new(_discardScratch , ZeroOffset , _discardScratch.Length) : new(_socketReceiveScratch , totalReceived , _maxMessageSize - totalReceived);
          result = await socket.ReceiveAsync(targetSegment , token).ConfigureAwait(false);

          if(result.MessageType == WebSocketMessageType.Close) { return; }

          if(!exceededBuffer)
          {
            totalReceived += result.Count;
            if(!result.EndOfMessage && totalReceived >= _maxMessageSize) { exceededBuffer = true; }
          }
        }
        while(!result.EndOfMessage);

        if(!exceededBuffer && result.MessageType == WebSocketMessageType.Binary && totalReceived > ZeroBytes) { EnqueueInboundFromScratch(totalReceived); }
      }
    }

    private int DequeueOutboundIntoScratch()
    {
      lock(_outboundLock)
      {
        if(_outboundCount == ZeroCount) { return ZeroBytes; }

        int payloadLength = _outboundLengths[_outboundHead];
        int storageOffset = _outboundHead * _maxMessageSize;
        Buffer.BlockCopy(_outboundStorage , storageOffset , _socketSendScratch , ZeroOffset , payloadLength);

        _outboundHead = (_outboundHead + QueueStep) % _queueCapacity;
        _outboundCount -= QueueStep;
        return payloadLength;
      }
    }

    private void EnqueueInboundFromScratch(int payloadLength)
    {
      lock(_inboundLock)
      {
        if(_inboundCount >= _queueCapacity) { return; }

        int storageOffset = _inboundTail * _maxMessageSize;
        Buffer.BlockCopy(_socketReceiveScratch , ZeroOffset , _inboundStorage , storageOffset , payloadLength);
        _inboundLengths[_inboundTail] = payloadLength;

        _inboundTail = (_inboundTail + QueueStep) % _queueCapacity;
        _inboundCount += QueueStep;
      }
    }
  }
}