namespace Runtime.Lobby
{
  public enum SessionLifecycleState : byte
  {
    Inactive = 0 ,
    Active = 1 ,
    Paused = 2 ,
    Reconnecting = 3 ,
    ReclaimingSeat = 4 ,
    AwaitingResync = 5 ,
    Failed = 6
  }
}