namespace Runtime.Transport
{
  using System;
  using System.Runtime.InteropServices;

  [StructLayout(LayoutKind.Sequential , Pack = 1)]
  public struct RelayFrameHeader : IEquatable<RelayFrameHeader>
  {
    private const int DeliveryModeOffset = 2;
    private const byte MaxDeliveryModeValue = (byte)TransportDeliveryMode.Reliable;
    private const int SenderOffset = 0;
    private const int TargetOffset = 1;

    public const byte BroadcastTargetPeerId = 0;
    public const int ByteSize = 3;

    public byte SenderPeerId;
    public byte TargetPeerId;
    public TransportDeliveryMode DeliveryMode;

    public readonly bool TryWriteTo(Span<byte> destination)
    {
      if(destination.Length < ByteSize) { return false; }

      destination[SenderOffset] = SenderPeerId;
      destination[TargetOffset] = TargetPeerId;
      destination[DeliveryModeOffset] = (byte)DeliveryMode;
      return true;
    }

    public static bool TryReadFrom(ReadOnlySpan<byte> source , out RelayFrameHeader header)
    {
      header = default;

      if(source.Length < ByteSize) { return false; }

      byte rawDeliveryMode = source[DeliveryModeOffset];
      if(rawDeliveryMode > MaxDeliveryModeValue) { return false; }

      header = new() { SenderPeerId = source[SenderOffset] , TargetPeerId = source[TargetOffset] , DeliveryMode = (TransportDeliveryMode)rawDeliveryMode };
      return true;
    }

    public readonly bool Equals(RelayFrameHeader other) { return SenderPeerId == other.SenderPeerId && TargetPeerId == other.TargetPeerId && DeliveryMode == other.DeliveryMode; }

    public readonly override bool Equals(object obj) => obj is RelayFrameHeader other && Equals(other);

    public readonly override int GetHashCode() => HashCode.Combine(SenderPeerId , TargetPeerId , DeliveryMode);

    public static bool operator ==(RelayFrameHeader left , RelayFrameHeader right) => left.Equals(right);

    public static bool operator !=(RelayFrameHeader left , RelayFrameHeader right) => !left.Equals(right);
  }
}