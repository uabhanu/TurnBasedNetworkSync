namespace Runtime.Transport
{
  using System;

  public interface IWebSocketClient : IDisposable
  {
    WebSocketConnectionState State{get;}
    bool IsConnected{get;}
    int MaxMessageSize{get;}

    bool TryConnect(string uri);
    void Close();
    bool TrySendBinary(ReadOnlySpan<byte> payload);
    bool TryReceiveBinary(Span<byte> destinationBuffer , out int bytesReceived);
    void Poll();
  }
}