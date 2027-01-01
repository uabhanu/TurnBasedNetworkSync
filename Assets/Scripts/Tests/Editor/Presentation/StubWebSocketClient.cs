namespace Tests.Editor.Presentation
{
  using Runtime.Transport;
  using System;
  using System.Collections.Generic;

  internal sealed class StubWebSocketClient : IWebSocketClient
  {
    private const int BufferCapacity = 256;
    private const int ZeroCount = 0;

    private readonly Queue<byte[]> _incoming = new();
    private readonly List<byte[]> _sent = new();

    private WebSocketConnectionState _state = WebSocketConnectionState.Disconnected;

    public WebSocketConnectionState State => _state;
    public bool IsConnected => _state == WebSocketConnectionState.Connected;
    public int MaxMessageSize => BufferCapacity;
    public IReadOnlyList<byte[]> SentFrames => _sent;

    public bool TryConnect(string uri)
    {
      _state = WebSocketConnectionState.Connecting;
      return true;
    }

    public void MarkConnected() => _state = WebSocketConnectionState.Connected;

    public void EnqueueIncoming(ReadOnlySpan<byte> frame) => _incoming.Enqueue(frame.ToArray());

    public void Poll() {}

    public bool TrySendBinary(ReadOnlySpan<byte> payload)
    {
      if(!IsConnected) { return false; }

      _sent.Add(payload.ToArray());
      return true;
    }

    public bool TryReceiveBinary(Span<byte> destination , out int bytesRead)
    {
      if(_incoming.Count == ZeroCount)
      {
        bytesRead = ZeroCount;
        return false;
      }

      byte[] next = _incoming.Dequeue();
      next.AsSpan().CopyTo(destination);
      bytesRead = next.Length;
      return true;
    }

    public void Close() => _state = WebSocketConnectionState.Disconnected;

    public void Dispose() => Close();
  }
}