namespace Runtime.Presentation
{
  public static class HudNumberTextCache
  {
    private const int MinCachedValue = 0;
    private const int MaxCachedInteger = 4096;
    private const int MaxCachedMilliseconds = 2000;
    private const int ArraySizeOffset = 1;
    private const string MillisecondsSuffix = " ms";

    private static readonly string[] IntegerLabels;
    private static readonly string[] MillisecondLabels;

    static HudNumberTextCache()
    {
      IntegerLabels = new string[MaxCachedInteger + ArraySizeOffset];
      for(int i = MinCachedValue ; i <= MaxCachedInteger ; i++) { IntegerLabels[i] = i.ToString(); }

      MillisecondLabels = new string[MaxCachedMilliseconds + ArraySizeOffset];
      for(int i = MinCachedValue ; i <= MaxCachedMilliseconds ; i++) { MillisecondLabels[i] = string.Concat(IntegerLabels[i] , MillisecondsSuffix); }
    }

    public static string GetIntegerLabel(int value)
    {
      if(value >= MinCachedValue && value <= MaxCachedInteger) { return IntegerLabels[value]; }

      return value.ToString();
    }

    public static string GetIntegerLabel(uint value)
    {
      if(value <= MaxCachedInteger) { return IntegerLabels[value]; }

      return value.ToString();
    }

    public static string GetMillisecondsLabel(ushort milliseconds)
    {
      if(milliseconds <= MaxCachedMilliseconds) { return MillisecondLabels[milliseconds]; }

      return string.Concat(milliseconds.ToString() , MillisecondsSuffix);
    }
  }
}