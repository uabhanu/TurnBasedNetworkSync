namespace Runtime.State
{
  using System;
  using System.Runtime.InteropServices;

  [StructLayout(LayoutKind.Sequential , Pack = 1)]
  public struct ProximityGameState : IEquatable<ProximityGameState>
  {
    public const int Columns = 12;
    public const int Rows = 8;
    public const int TotalCells = Columns * Rows;

    public const byte EmptyOwner = 0;
    public const byte Player1Id = 1;
    public const byte Player2Id = 2;

    public const byte FriendlyBuffIncrement = 1;
    public const byte MaxCellValue = byte.MaxValue;
    public const byte MaxTileValue = 20;
    public const byte MinTileValue = 1;

    private const ushort InitialScore = 0;
    private const int StartCellIndex = 0;
    private const ushort StatIncrement = 1;

    public uint SimulationTick;
    public byte ActivePlayerId;
    public byte NextTileValue;
    public XorShift32 TileDealer;

    public ByteBuffer96 Owners;
    public ByteBuffer96 Values;

    public ushort ScoreP1;
    public ushort ScoreP2;

    public ushort BuffUpsP1;
    public ushort BuffUpsP2;
    public ushort CapturesP1;
    public ushort CapturesP2;
    public ushort LossesP1;
    public ushort LossesP2;

    public void DrawNextTile() { NextTileValue = TileDealer.NextTileValue(); }

    public void RecordBuffUp(byte playerId)
    {
      if(playerId == Player1Id) { BuffUpsP1 += StatIncrement; }
      else if(playerId == Player2Id) { BuffUpsP2 += StatIncrement; }
    }

    public void RecordCapture(byte capturerId , byte previousOwnerId)
    {
      if(capturerId == Player1Id) { CapturesP1 += StatIncrement; }
      else if(capturerId == Player2Id) { CapturesP2 += StatIncrement; }

      if(previousOwnerId == Player1Id) { LossesP1 += StatIncrement; }
      else if(previousOwnerId == Player2Id) { LossesP2 += StatIncrement; }
    }

    public void RecalculateScores()
    {
      ushort s1 = InitialScore;
      ushort s2 = InitialScore;

      for(int i = StartCellIndex ; i < TotalCells ; i++)
      {
        byte owner = Owners[i];
        if(owner == Player1Id) { s1 += Values[i]; }
        else if(owner == Player2Id) { s2 += Values[i]; }
      }

      ScoreP1 = s1;
      ScoreP2 = s2;
    }

    public readonly bool Equals(ProximityGameState other) { return SimulationTick == other.SimulationTick && ActivePlayerId == other.ActivePlayerId && NextTileValue == other.NextTileValue && TileDealer.Equals(other.TileDealer) && ScoreP1 == other.ScoreP1 && ScoreP2 == other.ScoreP2 && BuffUpsP1 == other.BuffUpsP1 && BuffUpsP2 == other.BuffUpsP2 && CapturesP1 == other.CapturesP1 && CapturesP2 == other.CapturesP2 && LossesP1 == other.LossesP1 && LossesP2 == other.LossesP2 && Owners.Equals(other.Owners) && Values.Equals(other.Values); }

    public readonly override bool Equals(object obj) => obj is ProximityGameState other && Equals(other);

    public readonly override int GetHashCode()
    {
      HashCode hash = new();
      hash.Add(SimulationTick);
      hash.Add(ActivePlayerId);
      hash.Add(NextTileValue);
      hash.Add(TileDealer);
      hash.Add(ScoreP1);
      hash.Add(ScoreP2);
      hash.Add(BuffUpsP1);
      hash.Add(BuffUpsP2);
      hash.Add(CapturesP1);
      hash.Add(CapturesP2);
      hash.Add(LossesP1);
      hash.Add(LossesP2);
      hash.Add(Owners);
      hash.Add(Values);
      return hash.ToHashCode();
    }

    public static bool operator ==(ProximityGameState left , ProximityGameState right) => left.Equals(right);

    public static bool operator !=(ProximityGameState left , ProximityGameState right) => !left.Equals(right);
  }
}