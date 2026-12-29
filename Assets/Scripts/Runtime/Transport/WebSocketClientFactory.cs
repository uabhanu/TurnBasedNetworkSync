namespace Runtime.Transport
{
  public static class WebSocketClientFactory
  {
    public static IWebSocketClient Create(int maxMessageSize = WebSocketNetworkTransport.DefaultQueueCapacity , int queueCapacity = WebSocketNetworkTransport.DefaultQueueCapacity)
    {
      int resolvedMaxMessageSize = maxMessageSize < WebSocketNetworkTransport.DefaultMaxFrameSize ? WebSocketNetworkTransport.DefaultMaxFrameSize : maxMessageSize;

      #if UNITY_WEBGL && !UNITY_EDITOR
            return new WebGlWebSocketClient(resolvedMaxMessageSize , queueCapacity);
      #else
            return new ManagedWebSocketClient(resolvedMaxMessageSize , queueCapacity);
      #endif
    }
  }
}