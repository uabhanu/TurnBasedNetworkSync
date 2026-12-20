namespace Runtime.Presentation
{
  public static class TileValueTextCache
  {
    private const int ByteStateCount = 256;
    private const string EmptyLabel = "";
    private const byte EmptyTileValue = 0;
    private const int FirstNonEmptyTileValue = 1;

    private static readonly string[] CachedLabels = BuildCache();

    public static string GetLabel(byte value) { return value == EmptyTileValue ? EmptyLabel : CachedLabels[value]; }

    private static string[] BuildCache()
    {
      string[] labels = new string[ByteStateCount];
      labels[EmptyTileValue] = EmptyLabel;

      for(int i = FirstNonEmptyTileValue ; i < ByteStateCount ; i++) { labels[i] = i.ToString(); }

      return labels;
    }
  }
}