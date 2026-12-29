namespace Runtime.Transport
{
  public enum WebSocketConnectionState : byte
  {
    Disconnected = 0 ,
    Connecting = 1 ,
    Connected = 2 ,
    Closing = 3 ,
    Faulted = 4
  }
}