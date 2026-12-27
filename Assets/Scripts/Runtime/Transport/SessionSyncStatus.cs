namespace Runtime.Transport
{
  public enum SessionSyncStatus : byte
  {
    Idle = 0 ,
    Synchronised = 1 ,
    DesyncDetected = 2 ,
    AwaitingResync = 3
  }
}