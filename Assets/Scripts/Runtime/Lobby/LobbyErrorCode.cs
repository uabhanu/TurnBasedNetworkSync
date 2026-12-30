namespace Runtime.Lobby
{
  public enum LobbyErrorCode : byte
  {
    None = 0 ,
    RoomFull = 1 ,
    MatchAlreadyStarted = 2 ,
    InvalidRoomCode = 3 ,
    ProtocolMismatch = 4 ,
    NotHost = 5 ,
    InsufficientPlayers = 6 ,
    PlayersNotReady = 7 ,
    SeatUnavailable = 8
  }
}