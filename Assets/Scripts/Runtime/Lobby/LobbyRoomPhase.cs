namespace Runtime.Lobby
{
  public enum LobbyRoomPhase : byte
  {
    Disconnected = 0 ,
    Connecting = 1 ,
    WaitingForPlayers = 2 ,
    Starting = 3 ,
    InMatch = 4 ,
    Closed = 5
  }
}