namespace Runtime.Presentation
{
  public static class TileValueTextCache
  {
    private const int ByteStateCount = 256;
    private const byte EmptyTileValue = 0;
    private const string EmptyLabel = "";

    private static readonly string[] CachedLabels = BuildCache();

    public static string GetLabel(byte value) { return value == EmptyTileValue ? EmptyLabel : CachedLabels[value]; }

    private static string[] BuildCache()
    {
      var labels = new string[ByteStateCount];
      labels[EmptyTileValue] = EmptyLabel;

      for(int i = 1 ; i < ByteStateCount ; i++) { labels[i] = i.ToString(); }

      return labels;
    }
  }
}