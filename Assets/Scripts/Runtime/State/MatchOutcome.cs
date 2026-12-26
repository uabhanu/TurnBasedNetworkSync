namespace Runtime.State
{
  using System;
  using System.Runtime.InteropServices;

  [StructLayout(LayoutKind.Sequential , Pack = 1)]
  public readonly struct MatchOutcome : IEquatable<MatchOutcome>
  {
    private const byte BitShiftBase = 1;
    private const byte NoMask = 0;
    private const byte PlayerIdIndexOffset = 1;

    public const byte NoWinnerPlayerId = ProximityGameState.EmptyOwner;

    public readonly MatchPhase Phase;
    public readonly byte WinnerPlayerId;
    public readonly ushort WinningScore;
    public readonly bool IsDraw;
    public readonly byte TiedPlayersMask;
    public readonly byte TiedPlayerCount;

    public bool IsCompleted => Phase == MatchPhase.Completed;
    public bool HasWinner => IsCompleted && !IsDraw && WinnerPlayerId != NoWinnerPlayerId;

    public MatchOutcome(MatchPhase phase , byte winnerPlayerId , ushort winningScore , bool isDraw , byte tiedPlayersMask , byte tiedPlayerCount)
    {
      Phase = phase;
      WinnerPlayerId = winnerPlayerId;
      WinningScore = winningScore;
      IsDraw = isDraw;
      TiedPlayersMask = tiedPlayersMask;
      TiedPlayerCount = tiedPlayerCount;
    }

    public bool IsPlayerTiedForFirst(byte playerId)
    {
      if(playerId < ProximityGameState.Player1Id || playerId > ProximityGameState.MaxPlayerCount) { return false; }

      byte bit = (byte)(BitShiftBase << (playerId - PlayerIdIndexOffset));
      return (TiedPlayersMask & bit) != NoMask;
    }

    public bool Equals(MatchOutcome other) { return Phase == other.Phase && WinnerPlayerId == other.WinnerPlayerId && WinningScore == other.WinningScore && IsDraw == other.IsDraw && TiedPlayersMask == other.TiedPlayersMask && TiedPlayerCount == other.TiedPlayerCount; }

    public override bool Equals(object obj) => obj is MatchOutcome other && Equals(other);

    public override int GetHashCode() => HashCode.Combine(Phase , WinnerPlayerId , WinningScore , IsDraw , TiedPlayersMask , TiedPlayerCount);

    public static bool operator ==(MatchOutcome left , MatchOutcome right) => left.Equals(right);

    public static bool operator !=(MatchOutcome left , MatchOutcome right) => !left.Equals(right);
  }
}