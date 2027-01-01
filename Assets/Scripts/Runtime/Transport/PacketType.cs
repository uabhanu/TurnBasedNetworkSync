namespace Runtime.Transport
{
  public enum PacketType : byte
  {
    None = 0 ,
    MatchHandshake = 1 ,
    Command = 2 ,
    StateHashDigest = 3 ,
    SnapshotResync = 4 ,
    HoverPreview = 5
  }
}