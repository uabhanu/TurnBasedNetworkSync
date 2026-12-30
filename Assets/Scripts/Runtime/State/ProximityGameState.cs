namespace Runtime.State
{
  using System;
  using System.Runtime.InteropServices;

  [StructLayout(LayoutKind.Sequential , Pack = 1)]
  public struct ProximityGameState : IEquatable<ProximityGameState>
  {
    private const int CountStep = 1;
    private const int InitialCount = 0;
    private const byte InitialOccupiedCellCount = 0;
    private const ushort InitialStatValue = 0;
    private const int InvalidPlayerIndex = -1;
    private const byte OccupiedCellIncrement = 1;
    private const int Player1Index = 0;
    private const int Player2Index = 1;
    private const byte PlayerIdIncrement = 1;
    private const byte PlayerIdIndexOffset = 1;
    private const int StartCellIndex = 0;
    private const ushort StatIncrement = 1;
    private const byte TilesDealtIncrement = 1;
    private const byte TilesPlacedIncrement = 1;
    private const byte ZeroCells = 0;
    private const byte ZeroRemainingTiles = 0;

    public const int Columns = 12;
    public const int Rows = 8;
    public const int TotalCells = Columns * Rows;

    public const byte DefaultPlayerCount = MinPlayerCount;
    public const byte EmptyOwner = 0;
    public const byte HoleOwner = byte.MaxValue;
    public const byte MaxPlayerCount = 4;
    public const byte MinPlayerCount = 2;
    public const byte Player1Id = 1;
    public const byte Player2Id = 2;
    public const byte Player3Id = 3;
    public const byte Player4Id = 4;

    public const byte FriendlyBuffIncrement = 1;
    public const byte MaxCellValue = byte.MaxValue;
    public const byte MaxTileValue = 20;
    public const byte MinTileValue = 1;
    public const byte NoTileValue = 0;
    public const byte UnlimitedTileBudget = 0;

    public uint SimulationTick;
    public byte PlayerCount;
    public byte ActivePlayerId;
    public byte NextTileValue;
    public MatchPhase MatchPhase;
    public byte OccupiedCellCount;
    public byte TileBudget;
    public byte TilesDealt;
    public byte TilesPlaced;
    public byte HoleCount;
    public MatchRuleFlags RuleFlags;
    public byte TilesPerPlayer;
    public XorShift32 TileDealer;
    public XorShift32 TurnPrng;
    public ByteBuffer4 PlayerDeckCursors;

    public ByteBuffer96 Owners;
    public ByteBuffer96 Values;
    public ByteBuffer96 PlayerDecks;

    public UShortBuffer4 Scores;
    public UShortBuffer4 BuffUps;
    public UShortBuffer4 Captures;
    public UShortBuffer4 Losses;

    public readonly byte EffectivePlayerCount => ClampPlayerCount(PlayerCount);
    public readonly bool HasBalancedDecks => TilesPerPlayer > ZeroRemainingTiles;
    public readonly bool IsRandomTurnsEnabled => (RuleFlags & MatchRuleFlags.RandomTurns) != MatchRuleFlags.None;
    public readonly bool IsHolesEnabled => (RuleFlags & MatchRuleFlags.HolesEnabled) != MatchRuleFlags.None;
    public readonly byte PlayableCellCount => HoleCount >= TotalCells ? ZeroCells : (byte)(TotalCells - HoleCount);

    public readonly byte EffectiveDeckCapacity
    {
      get
      {
        byte playableCells = PlayableCellCount;
        if(TileBudget > UnlimitedTileBudget) { return TileBudget > playableCells ? playableCells : TileBudget; }

        if(HasBalancedDecks)
        {
          int balancedTotal = TilesPerPlayer * EffectivePlayerCount;
          return balancedTotal > playableCells ? playableCells : (byte)balancedTotal;
        }

        return playableCells;
      }
    }

    public readonly byte RemainingDeckTiles => TilesDealt >= EffectiveDeckCapacity ? ZeroRemainingTiles : (byte)(EffectiveDeckCapacity - TilesDealt);
    public readonly bool IsBoardFull => OccupiedCellCount >= PlayableCellCount;
    public readonly bool IsDeckExhausted => TilesDealt >= EffectiveDeckCapacity;
    public readonly bool IsTileBudgetExhausted => TileBudget > UnlimitedTileBudget && TilesPlaced >= EffectiveDeckCapacity;
    public readonly bool AreAllPlayerDecksDepleted => HasBalancedDecks && TilesPlaced >= EffectiveDeckCapacity;

    public ushort ScoreP1{readonly get => Scores[Player1Index]; set => Scores[Player1Index] = value;}
    public ushort ScoreP2{readonly get => Scores[Player2Index]; set => Scores[Player2Index] = value;}
    public ushort BuffUpsP1{readonly get => BuffUps[Player1Index]; set => BuffUps[Player1Index] = value;}
    public ushort BuffUpsP2{readonly get => BuffUps[Player2Index]; set => BuffUps[Player2Index] = value;}
    public ushort CapturesP1{readonly get => Captures[Player1Index]; set => Captures[Player1Index] = value;}
    public ushort CapturesP2{readonly get => Captures[Player2Index]; set => Captures[Player2Index] = value;}
    public ushort LossesP1{readonly get => Losses[Player1Index]; set => Losses[Player1Index] = value;}
    public ushort LossesP2{readonly get => Losses[Player2Index]; set => Losses[Player2Index] = value;}

    public static byte ClampPlayerCount(byte playerCount)
    {
      if(playerCount < MinPlayerCount) { return DefaultPlayerCount; }

      if(playerCount > MaxPlayerCount) { return MaxPlayerCount; }

      return playerCount;
    }

    public readonly bool IsValidPlayerId(byte playerId) => playerId >= Player1Id && playerId <= EffectivePlayerCount;

    public readonly bool IsCellHole(byte cellIndex) => cellIndex < TotalCells && Owners[cellIndex] == HoleOwner;

    public readonly byte GetRemainingPlayerTiles(byte playerId)
    {
      if(!HasBalancedDecks || !TryGetPlayerIndex(playerId , out int playerIndex)) { return ZeroRemainingTiles; }

      byte cursor = PlayerDeckCursors[playerIndex];
      return cursor >= TilesPerPlayer ? ZeroRemainingTiles : (byte)(TilesPerPlayer - cursor);
    }

    public readonly byte GetPlayerDeckTile(byte playerId , int cardIndex)
    {
      if(!HasBalancedDecks || !TryGetPlayerIndex(playerId , out int playerIndex) || cardIndex < StartCellIndex || cardIndex >= TilesPerPlayer) { return NoTileValue; }

      int deckOffset = (playerIndex * TilesPerPlayer) + cardIndex;
      return deckOffset < TotalCells ? PlayerDecks[deckOffset] : NoTileValue;
    }

    public readonly ushort GetScore(byte playerId) => TryGetPlayerIndex(playerId , out int index) ? Scores[index] : InitialStatValue;

    public readonly ushort GetBuffUps(byte playerId) => TryGetPlayerIndex(playerId , out int index) ? BuffUps[index] : InitialStatValue;

    public readonly ushort GetCaptures(byte playerId) => TryGetPlayerIndex(playerId , out int index) ? Captures[index] : InitialStatValue;

    public readonly ushort GetLosses(byte playerId) => TryGetPlayerIndex(playerId , out int index) ? Losses[index] : InitialStatValue;

    public bool TryDrawNextTile(out byte dealtTile)
    {
      if(MatchPhase == MatchPhase.Completed || IsBoardFull || IsDeckExhausted)
      {
        NextTileValue = NoTileValue;
        dealtTile = NoTileValue;
        return false;
      }

      if(HasBalancedDecks)
      {
        if(!TryGetPlayerIndex(ActivePlayerId , out int playerIndex))
        {
          NextTileValue = NoTileValue;
          dealtTile = NoTileValue;
          return false;
        }

        byte cursor = PlayerDeckCursors[playerIndex];
        if(cursor >= TilesPerPlayer)
        {
          NextTileValue = NoTileValue;
          dealtTile = NoTileValue;
          return false;
        }

        int deckOffset = (playerIndex * TilesPerPlayer) + cursor;
        dealtTile = PlayerDecks[deckOffset];
        PlayerDeckCursors[playerIndex] = (byte)(cursor + TilesDealtIncrement);
        NextTileValue = dealtTile;
        TilesDealt += TilesDealtIncrement;
        return true;
      }

      dealtTile = TileDealer.NextTileValue();
      NextTileValue = dealtTile;
      TilesDealt += TilesDealtIncrement;
      return true;
    }

    public void DrawNextTile() { TryDrawNextTile(out _); }

    public void SelectInitialActivePlayer()
    {
      if(IsRandomTurnsEnabled)
      {
        SelectRandomEligiblePlayer();
        return;
      }

      ActivePlayerId = Player1Id;
    }

    public void AdvanceActivePlayer()
    {
      byte effectiveCount = EffectivePlayerCount;

      if(IsRandomTurnsEnabled)
      {
        if(SelectRandomEligiblePlayer()) { return; }
      }

      byte candidate = ActivePlayerId >= effectiveCount || ActivePlayerId < Player1Id ? Player1Id : (byte)(ActivePlayerId + PlayerIdIncrement);
      if(!HasBalancedDecks)
      {
        ActivePlayerId = candidate;
        return;
      }

      for(byte offset = ZeroCells ; offset < effectiveCount ; offset += PlayerIdIncrement)
      {
        byte nextId = (byte)((((candidate - PlayerIdIndexOffset) + offset) % effectiveCount) + PlayerIdIndexOffset);
        if(GetRemainingPlayerTiles(nextId) > ZeroRemainingTiles)
        {
          ActivePlayerId = nextId;
          return;
        }
      }

      ActivePlayerId = candidate;
    }

    public void RecordTilePlaced() { TilesPlaced += TilesPlacedIncrement; }

    public void CompleteMatch()
    {
      MatchPhase = MatchPhase.Completed;
      NextTileValue = NoTileValue;
    }

    public void RecordBuffUp(byte playerId)
    {
      if(TryGetPlayerIndex(playerId , out int index)) { BuffUps[index] = (ushort)(BuffUps[index] + StatIncrement); }
    }

    public void RecordCapture(byte capturerId , byte previousOwnerId)
    {
      if(TryGetPlayerIndex(capturerId , out int capturerIndex)) { Captures[capturerIndex] = (ushort)(Captures[capturerIndex] + StatIncrement); }

      if(TryGetPlayerIndex(previousOwnerId , out int previousOwnerIndex)) { Losses[previousOwnerIndex] = (ushort)(Losses[previousOwnerIndex] + StatIncrement); }
    }

    public void RecalculateScores()
    {
      Scores.Clear();
      byte occupiedCount = InitialOccupiedCellCount;

      for(int i = StartCellIndex ; i < TotalCells ; i++)
      {
        if(TryGetPlayerIndex(Owners[i] , out int ownerIndex))
        {
          Scores[ownerIndex] = (ushort)(Scores[ownerIndex] + Values[i]);
          occupiedCount += OccupiedCellIncrement;
        }
      }

      OccupiedCellCount = occupiedCount;
    }

    public readonly ulong ComputeStateHash() => ProximityStateHasher.ComputeHash(in this);

    public readonly bool Equals(ProximityGameState other) { return SimulationTick == other.SimulationTick && PlayerCount == other.PlayerCount && ActivePlayerId == other.ActivePlayerId && NextTileValue == other.NextTileValue && MatchPhase == other.MatchPhase && OccupiedCellCount == other.OccupiedCellCount && TileBudget == other.TileBudget && TilesDealt == other.TilesDealt && TilesPlaced == other.TilesPlaced && HoleCount == other.HoleCount && RuleFlags == other.RuleFlags && TilesPerPlayer == other.TilesPerPlayer && TileDealer.Equals(other.TileDealer) && TurnPrng.Equals(other.TurnPrng) && PlayerDeckCursors.Equals(other.PlayerDeckCursors) && Scores.Equals(other.Scores) && BuffUps.Equals(other.BuffUps) && Captures.Equals(other.Captures) && Losses.Equals(other.Losses) && Owners.Equals(other.Owners) && Values.Equals(other.Values) && PlayerDecks.Equals(other.PlayerDecks); }

    public readonly override bool Equals(object obj) => obj is ProximityGameState other && Equals(other);

    public readonly override int GetHashCode()
    {
      HashCode hash = new();
      hash.Add(SimulationTick);
      hash.Add(PlayerCount);
      hash.Add(ActivePlayerId);
      hash.Add(NextTileValue);
      hash.Add(MatchPhase);
      hash.Add(OccupiedCellCount);
      hash.Add(TileBudget);
      hash.Add(TilesDealt);
      hash.Add(TilesPlaced);
      hash.Add(HoleCount);
      hash.Add(RuleFlags);
      hash.Add(TilesPerPlayer);
      hash.Add(TileDealer);
      hash.Add(TurnPrng);
      hash.Add(PlayerDeckCursors);
      hash.Add(Scores);
      hash.Add(BuffUps);
      hash.Add(Captures);
      hash.Add(Losses);
      hash.Add(Owners);
      hash.Add(Values);
      hash.Add(PlayerDecks);
      return hash.ToHashCode();
    }

    public static bool operator ==(ProximityGameState left , ProximityGameState right) => left.Equals(right);

    public static bool operator !=(ProximityGameState left , ProximityGameState right) => !left.Equals(right);

    private bool SelectRandomEligiblePlayer()
    {
      byte effectiveCount = EffectivePlayerCount;
      Span<byte> eligiblePlayers = stackalloc byte[MaxPlayerCount];
      int eligibleCount = InitialCount;

      for(byte playerId = Player1Id ; playerId <= effectiveCount ; playerId += PlayerIdIncrement)
      {
        if(!HasBalancedDecks || GetRemainingPlayerTiles(playerId) > ZeroRemainingTiles)
        {
          eligiblePlayers[eligibleCount] = playerId;
          eligibleCount += CountStep;
        }
      }

      if(eligibleCount == InitialCount) { return false; }

      int chosenIndex = (int)(TurnPrng.NextUint() % (uint)eligibleCount);
      ActivePlayerId = eligiblePlayers[chosenIndex];
      return true;
    }

    private readonly bool TryGetPlayerIndex(byte playerId , out int index)
    {
      if(!IsValidPlayerId(playerId))
      {
        index = InvalidPlayerIndex;
        return false;
      }

      index = playerId - PlayerIdIndexOffset;
      return true;
    }
  }
}