namespace Runtime.Presentation
{
  using Lobby;
  using State;
  using System;
  
  public struct MatchSetupConfig : IEquatable<MatchSetupConfig>
  {
    private const byte DefaultMaxHoles = 16;
    private const byte DefaultMinHoles = 8;
    private const byte MinAllowedHoles = 0;

    public const byte MaxSelectableHoles = 24;
    public const byte HoleStepSize = 4;

    public MatchPlayMode Mode;
    public byte PlayerCount;
    public bool FillEmptySeatsWithAi;
    public bool RandomTurns;
    public bool EnableHoles;
    public byte MinHoleCount;
    public byte MaxHoleCount;

    public static MatchSetupConfig CreateDefault() { return new() { Mode = MatchPlayMode.SinglePlayer , PlayerCount = ProximityGameState.DefaultPlayerCount , FillEmptySeatsWithAi = true , RandomTurns = false , EnableHoles = false , MinHoleCount = DefaultMinHoles , MaxHoleCount = DefaultMaxHoles }; }

    public readonly MatchSetupConfig Sanitised()
    {
      byte clampedPlayers = ProximityGameState.ClampPlayerCount(PlayerCount);
      byte clampedMin = MinHoleCount > MaxSelectableHoles ? MaxSelectableHoles : MinHoleCount;
      byte clampedMax = MaxHoleCount > MaxSelectableHoles ? MaxSelectableHoles : MaxHoleCount;

      if(clampedMin > clampedMax) { clampedMax = clampedMin; }

      return new() { Mode = Mode , PlayerCount = clampedPlayers , FillEmptySeatsWithAi = Mode == MatchPlayMode.SinglePlayer || FillEmptySeatsWithAi , RandomTurns = RandomTurns , EnableHoles = EnableHoles , MinHoleCount = clampedMin , MaxHoleCount = clampedMax };
    }

    public readonly MatchRulesConfig ToMatchRulesConfig()
    {
      MatchSetupConfig clean = Sanitised();
      return MatchRulesConfig.Create(clean.RandomTurns , clean.EnableHoles , clean.MinHoleCount , clean.MaxHoleCount).Sanitised();
    }

    public readonly byte ComputePreviewAiSeatMask(byte occupiedHumanMask)
    {
      MatchSetupConfig clean = Sanitised();
      if(clean.Mode == MatchPlayMode.SinglePlayer) { return SeatMaskUtility.BuildSinglePlayerAiMask(clean.PlayerCount , ProximityGameState.Player1Id); }

      if(!clean.FillEmptySeatsWithAi) { return SeatMaskUtility.EmptyMask; }

      return SeatMaskUtility.ComputeAutoFillAiMask(clean.PlayerCount , occupiedHumanMask);
    }

    public readonly byte ComputeFairBoardTileBudget()
    {
      MatchSetupConfig clean = Sanitised();
      MatchRulesConfig rules = clean.ToMatchRulesConfig();
      int holeCount = clean.EnableHoles ? rules.MaxHoleCount : MinAllowedHoles;
      int playableCells = ProximityGameState.TotalCells - holeCount;
      return (byte)((playableCells / clean.PlayerCount) * clean.PlayerCount);
    }

    public readonly LobbySeatOccupancy GetSeatOccupancy(byte seatId , in RoomSeatRoster roster , bool hasJoinedOnlineRoom)
    {
      MatchSetupConfig clean = Sanitised();
      byte activeSeatLimit = hasJoinedOnlineRoom && roster.MaxPlayerCount >= ProximityGameState.MinPlayerCount ? roster.MaxPlayerCount : clean.PlayerCount;

      if(seatId < ProximityGameState.Player1Id || seatId > activeSeatLimit) { return LobbySeatOccupancy.Empty; }

      if(clean.Mode == MatchPlayMode.SinglePlayer) { return seatId == ProximityGameState.Player1Id ? LobbySeatOccupancy.HumanReady : LobbySeatOccupancy.Ai; }

      if(!hasJoinedOnlineRoom)
      {
        if(seatId == ProximityGameState.Player1Id) { return LobbySeatOccupancy.Human; }

        return clean.FillEmptySeatsWithAi ? LobbySeatOccupancy.Ai : LobbySeatOccupancy.Empty;
      }

      if(roster.IsSeatOccupied(seatId)) { return roster.IsSeatReady(seatId) ? LobbySeatOccupancy.HumanReady : LobbySeatOccupancy.Human; }

      return clean.FillEmptySeatsWithAi ? LobbySeatOccupancy.Ai : LobbySeatOccupancy.Empty;
    }

    public readonly bool Equals(MatchSetupConfig other) { return Mode == other.Mode && PlayerCount == other.PlayerCount && FillEmptySeatsWithAi == other.FillEmptySeatsWithAi && RandomTurns == other.RandomTurns && EnableHoles == other.EnableHoles && MinHoleCount == other.MinHoleCount && MaxHoleCount == other.MaxHoleCount; }

    public readonly override bool Equals(object obj) => obj is MatchSetupConfig other && Equals(other);

    public readonly override int GetHashCode() => HashCode.Combine(Mode , PlayerCount , FillEmptySeatsWithAi , RandomTurns , EnableHoles , MinHoleCount , MaxHoleCount);

    public static bool operator ==(MatchSetupConfig left , MatchSetupConfig right) => left.Equals(right);

    public static bool operator !=(MatchSetupConfig left , MatchSetupConfig right) => !left.Equals(right);
  }
}