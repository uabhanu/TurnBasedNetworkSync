namespace Runtime.Transport
{
  using System;
  using System.Runtime.InteropServices;

  [StructLayout(LayoutKind.Sequential , Pack = 1)]
  public struct HoverPreviewPacket : IEquatable<HoverPreviewPacket>
  {
    public const byte ClearedCellIndex = byte.MaxValue;

    public uint SimulationTick;
    public byte SenderPlayerId;
    public byte CellIndex;

    public readonly bool Equals(HoverPreviewPacket other) { return SimulationTick == other.SimulationTick && SenderPlayerId == other.SenderPlayerId && CellIndex == other.CellIndex; }

    public readonly override bool Equals(object obj) => obj is HoverPreviewPacket other && Equals(other);

    public readonly override int GetHashCode() => HashCode.Combine(SimulationTick , SenderPlayerId , CellIndex);

    public static bool operator ==(HoverPreviewPacket left , HoverPreviewPacket right) => left.Equals(right);

    public static bool operator !=(HoverPreviewPacket left , HoverPreviewPacket right) => !left.Equals(right);
  }
}