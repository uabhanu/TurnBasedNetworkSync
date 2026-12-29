namespace Runtime.Transport
{
  using System;
  
  #if UNITY_WEBGL && !UNITY_EDITOR
    using System.Runtime.InteropServices;
  #endif

  public sealed class WebGlWebSocketClient : IWebSocketClient
  {
    private const int MinMessageSize = 1;
    private const int MinQueueCapacity = 1;
    private const int ZeroBytes = 0;

    #if UNITY_WEBGL && !UNITY_EDITOR
        private const int InvalidHandle = 0;
        private const int NativeTrue = 1;
        private const int ZeroOffset = 0;

        private readonly byte[] _interopBuffer;
        private int _handle;
    #endif

    private readonly int _maxMessageSize;
    private readonly int _queueCapacity;

    public const int DefaultQueueCapacity = 64;

    public WebSocketConnectionState State
    {
      get
      {
        #if UNITY_WEBGL && !UNITY_EDITOR
                return _handle == InvalidHandle ? WebSocketConnectionState.Disconnected : (WebSocketConnectionState)ProximityWs_GetState(_handle);
        #else
                return WebSocketConnectionState.Disconnected;
        #endif
      }
    }

    public bool IsConnected => State == WebSocketConnectionState.Connected;
    public int MaxMessageSize => _maxMessageSize;
    public int QueueCapacity => _queueCapacity;

    public WebGlWebSocketClient(int maxMessageSize , int queueCapacity = DefaultQueueCapacity)
    {
      _maxMessageSize = maxMessageSize < MinMessageSize ? ProximityPacketCodec.MaxPacketSize + RelayFrameHeader.ByteSize : maxMessageSize;
      _queueCapacity = queueCapacity < MinQueueCapacity ? DefaultQueueCapacity : queueCapacity;

      #if UNITY_WEBGL && !UNITY_EDITOR
            _interopBuffer = new byte[_maxMessageSize];
            _handle = ProximityWs_Create(_maxMessageSize , _queueCapacity);
      #endif
    }

    public bool TryConnect(string uri)
    {
      if(string.IsNullOrWhiteSpace(uri)) { return false; }

      #if UNITY_WEBGL && !UNITY_EDITOR
            if(_handle == InvalidHandle) { return false; }
            return ProximityWs_Connect(_handle , uri) == NativeTrue;
      #else
            return false;
      #endif
    }

    public void Close()
    {
      #if UNITY_WEBGL && !UNITY_EDITOR
            if(_handle != InvalidHandle) { ProximityWs_Close(_handle); }
      #endif
    }

    public bool TrySendBinary(ReadOnlySpan<byte> payload)
    {
      if(payload.IsEmpty || payload.Length > _maxMessageSize) { return false; }

      #if UNITY_WEBGL && !UNITY_EDITOR
            if(_handle == InvalidHandle || !IsConnected) { return false; }

            payload.CopyTo(_interopBuffer);
            return ProximityWs_SendBinary(_handle , _interopBuffer , payload.Length) == NativeTrue;
      #else
            return false;
      #endif
    }

    public bool TryReceiveBinary(Span<byte> destinationBuffer , out int bytesReceived)
    {
      bytesReceived = ZeroBytes;

      #if UNITY_WEBGL && !UNITY_EDITOR
            if(_handle == InvalidHandle) { return false; }

            int received = ProximityWs_DequeueBinary(_handle , _interopBuffer , _interopBuffer.Length);
            if(received <= ZeroBytes || received > destinationBuffer.Length) { return false; }

            new ReadOnlySpan<byte>(_interopBuffer , ZeroOffset , received).CopyTo(destinationBuffer);
            bytesReceived = received;
            return true;
      #else
            return false;
      #endif
    }

    public void Poll() {}

    public void Dispose()
    {
      #if UNITY_WEBGL && !UNITY_EDITOR
            if(_handle == InvalidHandle) { return; }

            ProximityWs_Destroy(_handle);
            _handle = InvalidHandle;
      #endif
    }

      #if UNITY_WEBGL && !UNITY_EDITOR
          [DllImport("__Internal")]
          private static extern int ProximityWs_Create(int maxMessageSize , int maxQueueCount);

          [DllImport("__Internal")]
          private static extern int ProximityWs_Connect(int handle , string url);

          [DllImport("__Internal")]
          private static extern int ProximityWs_GetState(int handle);

          [DllImport("__Internal")]
          private static extern int ProximityWs_SendBinary(int handle , byte[] data , int length);

          [DllImport("__Internal")]
          private static extern int ProximityWs_DequeueBinary(int handle , byte[] destination , int destinationCapacity);

          [DllImport("__Internal")]
          private static extern void ProximityWs_Close(int handle);

          [DllImport("__Internal")]
          private static extern void ProximityWs_Destroy(int handle);
      #endif
  }
}