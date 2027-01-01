namespace Runtime.Lobby
{
  public enum LobbyMessageType : byte
  {
    None = 0 ,
    JoinRoom = 1 ,
    SeatRoster = 2 ,
    SetReady = 3 ,
    MatchHandshake = 4 ,
    RoomError = 5 ,
    RejoinSeat = 6 ,
    RejoinAck = 7 ,
    SetDisplayName = 8 ,
    SeatProfiles = 9
  }
}