namespace Runtime.Transport
{
  using Commands;
  using System;
  using System.Runtime.InteropServices;

  [StructLayout(LayoutKind.Sequential , Pack = 1)]
  public struct CommandPacket : IEquatable<CommandPacket>
  {
    public uint SequenceNumber;
    public PlaceTileCommand Command;

    public readonly bool Equals(CommandPacket other) { return SequenceNumber == other.SequenceNumber && Command.Equals(other.Command); }

    public readonly override bool Equals(object obj) => obj is CommandPacket other && Equals(other);

    public readonly override int GetHashCode() => HashCode.Combine(SequenceNumber , Command);

    public static bool operator ==(CommandPacket left , CommandPacket right) => left.Equals(right);

    public static bool operator !=(CommandPacket left , CommandPacket right) => !left.Equals(right);
  }
}