namespace Runtime.State
{
  public enum MoveValidationResult : byte
  {
    Valid = 0 ,
    MatchCompleted = 1 ,
    InvalidPlayer = 2 ,
    WrongTurn = 3 ,
    CellOutOfBounds = 4 ,
    CellOccupied = 5 ,
    InvalidTileValue = 6 ,
    CellBlockedByHole = 7
  }
}