namespace Runtime.Transport
{
  using System;
  using System.Runtime.InteropServices;

  public static class ProximityPacketCodec
  {
    private const int FirstElementIndex = 0;
    private const int HeaderOffset = 0;
    private const int MinElementCount = 1;
    private const int SingleElementCount = 1;
    private const int ZeroBytesWritten = 0;

    private static readonly int CommandPayloadSize = GetBlittedSize<CommandPacket>();
    private static readonly int HeaderByteSize = GetBlittedSize<PacketHeader>();
    private static readonly int HoverPreviewPayloadSize = GetBlittedSize<HoverPreviewPacket>();
    private static readonly int MatchHandshakePayloadSize = GetBlittedSize<MatchHandshakePacket>();
    private static readonly int SnapshotResyncPayloadSize = GetBlittedSize<SnapshotResyncPacket>();
    private static readonly int StateHashDigestPayloadSize = GetBlittedSize<StateHashDigestPacket>();

    public static readonly int CommandPacketSize = HeaderByteSize + CommandPayloadSize;
    public static readonly int HeaderSize = HeaderByteSize;
    public static readonly int HoverPreviewPacketSize = HeaderByteSize + HoverPreviewPayloadSize;
    public static readonly int MatchHandshakePacketSize = HeaderByteSize + MatchHandshakePayloadSize;
    public static readonly int MaxPacketSize = HeaderByteSize + Math.Max(Math.Max(Math.Max(MatchHandshakePayloadSize , CommandPayloadSize) , HoverPreviewPayloadSize) , Math.Max(StateHashDigestPayloadSize , SnapshotResyncPayloadSize));
    public static readonly int SnapshotResyncPacketSize = HeaderByteSize + SnapshotResyncPayloadSize;
    public static readonly int StateHashDigestPacketSize = HeaderByteSize + StateHashDigestPayloadSize;

    public static bool TryPeekHeader(ReadOnlySpan<byte> source , out PacketHeader header)
    {
      header = default;

      if(source.Length < HeaderByteSize) { return false; }

      ReadOnlySpan<PacketHeader> headerSpan = MemoryMarshal.Cast<byte , PacketHeader>(source.Slice(HeaderOffset , HeaderByteSize));
      if(headerSpan.Length < MinElementCount) { return false; }

      PacketHeader candidate = headerSpan[FirstElementIndex];
      if(candidate.ProtocolVersion != PacketHeader.CurrentProtocolVersion || candidate.Type == PacketType.None) { return false; }

      int expectedTotalBytes = HeaderByteSize + candidate.PayloadLength;
      if(source.Length < expectedTotalBytes) { return false; }

      header = candidate;
      return true;
    }

    public static bool TryEncodeMatchHandshake(in MatchHandshakePacket packet , Span<byte> destination , out int bytesWritten) => TryEncode(PacketType.MatchHandshake , in packet , MatchHandshakePayloadSize , destination , out bytesWritten);

    public static bool TryDecodeMatchHandshake(ReadOnlySpan<byte> source , out MatchHandshakePacket packet) => TryDecode(PacketType.MatchHandshake , MatchHandshakePayloadSize , source , out packet);

    public static bool TryEncodeCommand(in CommandPacket packet , Span<byte> destination , out int bytesWritten) => TryEncode(PacketType.Command , in packet , CommandPayloadSize , destination , out bytesWritten);

    public static bool TryDecodeCommand(ReadOnlySpan<byte> source , out CommandPacket packet) => TryDecode(PacketType.Command , CommandPayloadSize , source , out packet);

    public static bool TryEncodeStateHashDigest(in StateHashDigestPacket packet , Span<byte> destination , out int bytesWritten) => TryEncode(PacketType.StateHashDigest , in packet , StateHashDigestPayloadSize , destination , out bytesWritten);

    public static bool TryDecodeStateHashDigest(ReadOnlySpan<byte> source , out StateHashDigestPacket packet) => TryDecode(PacketType.StateHashDigest , StateHashDigestPayloadSize , source , out packet);

    public static bool TryEncodeSnapshotResync(in SnapshotResyncPacket packet , Span<byte> destination , out int bytesWritten) => TryEncode(PacketType.SnapshotResync , in packet , SnapshotResyncPayloadSize , destination , out bytesWritten);

    public static bool TryDecodeSnapshotResync(ReadOnlySpan<byte> source , out SnapshotResyncPacket packet) => TryDecode(PacketType.SnapshotResync , SnapshotResyncPayloadSize , source , out packet);

    public static bool TryEncodeHoverPreview(in HoverPreviewPacket packet , Span<byte> destination , out int bytesWritten) => TryEncode(PacketType.HoverPreview , in packet , HoverPreviewPayloadSize , destination , out bytesWritten);

    public static bool TryDecodeHoverPreview(ReadOnlySpan<byte> source , out HoverPreviewPacket packet) => TryDecode(PacketType.HoverPreview , HoverPreviewPayloadSize , source , out packet);

    private static bool TryEncode<TPacket>(PacketType type , in TPacket packet , int payloadSize , Span<byte> destination , out int bytesWritten) where TPacket : struct
    {
      bytesWritten = ZeroBytesWritten;

      int totalSize = HeaderByteSize + payloadSize;
      if(destination.Length < totalSize) { return false; }

      PacketHeader header = new() { ProtocolVersion = PacketHeader.CurrentProtocolVersion , Type = type , PayloadLength = (ushort)payloadSize };

      Span<PacketHeader> headerTarget = MemoryMarshal.Cast<byte , PacketHeader>(destination.Slice(HeaderOffset , HeaderByteSize));
      Span<TPacket> payloadTarget = MemoryMarshal.Cast<byte , TPacket>(destination.Slice(HeaderByteSize , payloadSize));

      if(headerTarget.Length < MinElementCount || payloadTarget.Length < MinElementCount) { return false; }

      headerTarget[FirstElementIndex] = header;
      payloadTarget[FirstElementIndex] = packet;
      bytesWritten = totalSize;
      return true;
    }

    private static bool TryDecode<TPacket>(PacketType expectedType , int expectedPayloadSize , ReadOnlySpan<byte> source , out TPacket packet) where TPacket : struct
    {
      packet = default;

      if(!TryPeekHeader(source , out PacketHeader header)) { return false; }

      if(header.Type != expectedType || header.PayloadLength != expectedPayloadSize) { return false; }

      ReadOnlySpan<TPacket> payloadSpan = MemoryMarshal.Cast<byte , TPacket>(source.Slice(HeaderByteSize , expectedPayloadSize));
      if(payloadSpan.Length < MinElementCount) { return false; }

      packet = payloadSpan[FirstElementIndex];
      return true;
    }

    private static int GetBlittedSize<TPacket>() where TPacket : struct => MemoryMarshal.AsBytes(new TPacket[SingleElementCount].AsSpan()).Length;
  }
}