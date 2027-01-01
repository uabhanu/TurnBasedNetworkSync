namespace Runtime.Lobby
{
  using State;
  using System;
  using System.Text;
  using UnityEngine;

  public static class PlayerDisplayNameUtility
  {
    private static readonly string[] FallbackSeatNames = { "PLAYER 1" , "PLAYER 2" , "PLAYER 3" , "PLAYER 4" };
    
    private const int DoubleCharStep = 2;
    private const int LastCharOffset = 1;
    private const int StartIndex = 0;
    private const int ZeroCount = 0;

    public const int MaxDisplayNameByteLength = 24;
    public const int MaxDisplayNameLength = 16;
    public const string PlayerPrefsKey = "Proximity.PlayerDisplayName";

    public static string Sanitise(string rawName)
    {
      if(string.IsNullOrWhiteSpace(rawName)) { return string.Empty; }

      Span<char> buffer = stackalloc char[MaxDisplayNameLength];
      int writeCount = ZeroCount;
      bool pendingSpace = false;

      for(int i = StartIndex ; i < rawName.Length ; i++)
      {
        char current = rawName[i];
        if(char.IsControl(current)) { continue; }

        if(char.IsWhiteSpace(current))
        {
          if(writeCount > ZeroCount) { pendingSpace = true; }

          continue;
        }

        int neededChars = pendingSpace ? DoubleCharStep : LastCharOffset;
        if(writeCount + neededChars > MaxDisplayNameLength) { break; }

        if(pendingSpace)
        {
          buffer[writeCount++] = ' ';
          pendingSpace = false;
        }

        buffer[writeCount++] = current;
      }

      while(writeCount > ZeroCount && (char.IsHighSurrogate(buffer[writeCount - LastCharOffset]) || char.IsWhiteSpace(buffer[writeCount - LastCharOffset]) || Encoding.UTF8.GetByteCount(buffer.Slice(StartIndex , writeCount)) > MaxDisplayNameByteLength)) { writeCount--; }

      return writeCount == ZeroCount ? string.Empty : new string(buffer.Slice(StartIndex , writeCount));
    }

    public static string LoadSavedDisplayName() => Sanitise(PlayerPrefs.GetString(PlayerPrefsKey , string.Empty));

    public static void SaveDisplayName(string displayName)
    {
      PlayerPrefs.SetString(PlayerPrefsKey , Sanitise(displayName));
      PlayerPrefs.Save();
    }

    public static string FormatFallbackSeatName(byte seatId)
    {
      int index = seatId - ProximityGameState.Player1Id;
      if(index < StartIndex || index >= FallbackSeatNames.Length) { return FallbackSeatNames[StartIndex]; }

      return FallbackSeatNames[index];
    }
  }
}