namespace Runtime.Lobby
{
  using System;

  public static class RoomCodeUtility
  {
    private const string AllowedAlphabet = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789";
    private const uint AlphabetMask = 31u;
    private const uint FallbackSeed = 0x9E3779B9u;
    private const char HyphenChar = '-';
    private const int InvalidAlphabetIndex = -1;
    private const int StartIndex = 0;
    private const int XorShiftA = 13;
    private const int XorShiftB = 17;
    private const int XorShiftC = 5;
    private const uint ZeroSeed = 0u;

    public const int RoomCodeLength = 6;

    public static bool TryGenerateCode(uint seed , Span<char> destination)
    {
      if(destination.Length < RoomCodeLength) { return false; }

      uint state = seed == ZeroSeed ? FallbackSeed : seed;

      for(int i = StartIndex ; i < RoomCodeLength ; i++)
      {
        state ^= state << XorShiftA;
        state ^= state >> XorShiftB;
        state ^= state << XorShiftC;
        destination[i] = AllowedAlphabet[(int)(state & AlphabetMask)];
      }

      return true;
    }

    public static string CreateCodeString(uint seed)
    {
      Span<char> buffer = stackalloc char[RoomCodeLength];
      TryGenerateCode(seed , buffer);
      return new(buffer);
    }

    public static bool TryNormalise(ReadOnlySpan<char> rawInput , Span<char> destination)
    {
      if(rawInput.IsEmpty || destination.Length < RoomCodeLength) { return false; }

      int writeIndex = StartIndex;

      for(int i = StartIndex ; i < rawInput.Length ; i++)
      {
        char current = rawInput[i];
        if(char.IsWhiteSpace(current) || current == HyphenChar) { continue; }

        if(writeIndex >= RoomCodeLength) { return false; }

        char upper = char.ToUpperInvariant(current);
        if(AllowedAlphabet.IndexOf(upper) == InvalidAlphabetIndex) { return false; }

        destination[writeIndex] = upper;
        writeIndex++;
      }

      return writeIndex == RoomCodeLength;
    }

    public static bool IsValid(ReadOnlySpan<char> roomCode)
    {
      if(roomCode.Length != RoomCodeLength) { return false; }

      for(int i = StartIndex ; i < RoomCodeLength ; i++)
      {
        if(AllowedAlphabet.IndexOf(roomCode[i]) == InvalidAlphabetIndex) { return false; }
      }

      return true;
    }
  }
}