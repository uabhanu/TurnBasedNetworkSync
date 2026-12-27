namespace Runtime.Transport
{
  using System;
  using System.Runtime.InteropServices;

  [StructLayout(LayoutKind.Sequential , Pack = 1)]
  public struct PacketHeader : IEquatable<PacketHeader>
  {
    public const byte CurrentProtocolVersion = 1;

    public byte ProtocolVersion;
    public PacketType Type;
    public ushort PayloadLength;

    public readonly bool Equals(PacketHeader other) { return ProtocolVersion == other.ProtocolVersion && Type == other.Type && PayloadLength == other.PayloadLength; }

    public readonly override bool Equals(object obj) => obj is PacketHeader other && Equals(other);

    public readonly override int GetHashCode() => HashCode.Combine(ProtocolVersion , Type , PayloadLength);

    public static bool operator ==(PacketHeader left , PacketHeader right) => left.Equals(right);

    public static bool operator !=(PacketHeader left , PacketHeader right) => !left.Equals(right);
  }
}