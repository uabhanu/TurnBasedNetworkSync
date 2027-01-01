namespace Tests.Editor.Transport
{
  using NUnit.Framework;
  using Runtime.Commands;
  using Runtime.Simulation;
  using Runtime.State;
  using Runtime.Transport;
  using System;

  [TestFixture]
  public sealed class ProximityPacketCodecTests
  {
    private const byte CellOne = 1;
    private const byte CellThree = 3;
    private const byte CellTwo = 2;
    private const byte CellZero = 0;
    private const uint CommandIdFour = 4u;
    private const uint CommandIdOne = 1u;
    private const uint CommandIdThree = 3u;
    private const uint CommandIdTwo = 2u;
    private const int ExpectedHeaderByteSize = 4;
    private const byte InvalidProtocolVersion = 99;
    private const int ProtocolVersionByteIndex = 0;
    private const uint SequenceNumberSeven = 7u;
    private const int ShortBufferLength = 2;
    private const uint TestSeed = 1337u;
    private const uint TickFour = 4u;
    private const uint TickOne = 1u;
    private const uint TickTwo = 2u;
    private const uint TickZero = 0u;
    private const byte TileBudgetFortyEight = 48;
    private const byte TileValueEighteen = 18;
    private const byte TileValueFourteen = 14;
    private const byte TileValueSix = 6;
    private const byte TileValueTen = 10;
    private const int TruncatedByteCount = 1;
    private const long ZeroAllocatedBytes = 0L;
    private const int ZeroBytes = 0;
    private const int ZeroOffset = 0;

    [Test]
    public void MatchHandshakePacket_EncodeAndDecodeRoundTrip_PreservesAllFields_WithZeroHeapAllocations()
    {
      WarmUpJitPaths();

      byte[] buffer = new byte[ProximityPacketCodec.MaxPacketSize];
      MatchHandshakePacket original = new() { MatchSeed = TestSeed , PlayerCount = ProximityGameState.MaxPlayerCount , AssignedPlayerId = ProximityGameState.Player3Id , TileBudget = TileBudgetFortyEight , HostPlayerId = ProximityGameState.Player1Id };

      long allocatedBefore = GC.GetAllocatedBytesForCurrentThread();

      bool encoded = ProximityPacketCodec.TryEncodeMatchHandshake(in original , buffer , out int bytesWritten);
      ReadOnlySpan<byte> frame = new(buffer , ZeroOffset , bytesWritten);
      bool peeked = ProximityPacketCodec.TryPeekHeader(frame , out PacketHeader header);
      bool decoded = ProximityPacketCodec.TryDecodeMatchHandshake(frame , out MatchHandshakePacket result);

      long allocatedBytes = GC.GetAllocatedBytesForCurrentThread() - allocatedBefore;

      Assert.That(allocatedBytes , Is.EqualTo(ZeroAllocatedBytes));
      Assert.That(encoded , Is.True);
      Assert.That(bytesWritten , Is.EqualTo(ProximityPacketCodec.MatchHandshakePacketSize));
      Assert.That(peeked , Is.True);
      Assert.That(header.ProtocolVersion , Is.EqualTo(PacketHeader.CurrentProtocolVersion));
      Assert.That(header.Type , Is.EqualTo(PacketType.MatchHandshake));
      Assert.That(decoded , Is.True);
      Assert.That(result , Is.EqualTo(original));
    }

    [Test]
    public void CommandPacket_EncodeAndDecodeRoundTrip_PreservesAllFields_WithZeroHeapAllocations()
    {
      WarmUpJitPaths();

      byte[] buffer = new byte[ProximityPacketCodec.MaxPacketSize];
      CommandPacket original = new() { SequenceNumber = SequenceNumberSeven , Command = new() { CommandId = CommandIdThree , TargetTick = TickTwo , PlayerId = ProximityGameState.Player2Id , CellIndex = CellThree , TileValue = TileValueFourteen } };

      long allocatedBefore = GC.GetAllocatedBytesForCurrentThread();

      bool encoded = ProximityPacketCodec.TryEncodeCommand(in original , buffer , out int bytesWritten);
      ReadOnlySpan<byte> frame = new(buffer , ZeroOffset , bytesWritten);
      bool peeked = ProximityPacketCodec.TryPeekHeader(frame , out PacketHeader header);
      bool decoded = ProximityPacketCodec.TryDecodeCommand(frame , out CommandPacket result);

      long allocatedBytes = GC.GetAllocatedBytesForCurrentThread() - allocatedBefore;

      Assert.That(allocatedBytes , Is.EqualTo(ZeroAllocatedBytes));
      Assert.That(encoded , Is.True);
      Assert.That(bytesWritten , Is.EqualTo(ProximityPacketCodec.CommandPacketSize));
      Assert.That(peeked , Is.True);
      Assert.That(header.Type , Is.EqualTo(PacketType.Command));
      Assert.That(decoded , Is.True);
      Assert.That(result , Is.EqualTo(original));
    }

    [Test]
    public void StateHashDigestPacket_EncodeAndDecodeRoundTrip_Preserves64BitHash_WithZeroHeapAllocations()
    {
      WarmUpJitPaths();

      ProximityRollbackReconciler reconciler = CreateProgressedFourPlayerReconciler();
      byte[] buffer = new byte[ProximityPacketCodec.MaxPacketSize];
      StateHashDigestPacket original = new() { SimulationTick = reconciler.CurrentState.SimulationTick , StateHash = reconciler.CurrentStateHash , SenderPlayerId = ProximityGameState.Player4Id };

      long allocatedBefore = GC.GetAllocatedBytesForCurrentThread();

      bool encoded = ProximityPacketCodec.TryEncodeStateHashDigest(in original , buffer , out int bytesWritten);
      ReadOnlySpan<byte> frame = new(buffer , ZeroOffset , bytesWritten);
      bool peeked = ProximityPacketCodec.TryPeekHeader(frame , out PacketHeader header);
      bool decoded = ProximityPacketCodec.TryDecodeStateHashDigest(frame , out StateHashDigestPacket result);

      long allocatedBytes = GC.GetAllocatedBytesForCurrentThread() - allocatedBefore;

      Assert.That(allocatedBytes , Is.EqualTo(ZeroAllocatedBytes));
      Assert.That(encoded , Is.True);
      Assert.That(bytesWritten , Is.EqualTo(ProximityPacketCodec.StateHashDigestPacketSize));
      Assert.That(peeked , Is.True);
      Assert.That(header.Type , Is.EqualTo(PacketType.StateHashDigest));
      Assert.That(decoded , Is.True);
      Assert.That(result , Is.EqualTo(original));
    }

    [Test]
    public void SnapshotResyncPacket_EncodeAndDecodeRoundTrip_PreservesFullGameStateAndHash_WithZeroHeapAllocations()
    {
      WarmUpJitPaths();

      ProximityRollbackReconciler reconciler = CreateProgressedFourPlayerReconciler();
      byte[] buffer = new byte[ProximityPacketCodec.MaxPacketSize];
      SnapshotResyncPacket original = new() { AuthoritativeTick = reconciler.CurrentState.SimulationTick , StateHash = reconciler.CurrentStateHash , State = reconciler.CurrentState };

      long allocatedBefore = GC.GetAllocatedBytesForCurrentThread();

      bool encoded = ProximityPacketCodec.TryEncodeSnapshotResync(in original , buffer , out int bytesWritten);
      ReadOnlySpan<byte> frame = new(buffer , ZeroOffset , bytesWritten);
      bool peeked = ProximityPacketCodec.TryPeekHeader(frame , out PacketHeader header);
      bool decoded = ProximityPacketCodec.TryDecodeSnapshotResync(frame , out SnapshotResyncPacket result);
      ulong recomputedHash = result.State.ComputeStateHash();

      long allocatedBytes = GC.GetAllocatedBytesForCurrentThread() - allocatedBefore;

      Assert.That(allocatedBytes , Is.EqualTo(ZeroAllocatedBytes));
      Assert.That(encoded , Is.True);
      Assert.That(bytesWritten , Is.EqualTo(ProximityPacketCodec.SnapshotResyncPacketSize));
      Assert.That(peeked , Is.True);
      Assert.That(header.Type , Is.EqualTo(PacketType.SnapshotResync));
      Assert.That(decoded , Is.True);
      Assert.That(result , Is.EqualTo(original));
      Assert.That(result.AuthoritativeTick , Is.EqualTo(TickFour));
      Assert.That(recomputedHash , Is.EqualTo(original.StateHash));
    }

    [Test]
    public void HoverPreviewPacket_EncodeAndDecodeRoundTrip_PreservesAllFields_WithZeroHeapAllocations()
    {
      WarmUpJitPaths();

      byte[] buffer = new byte[ProximityPacketCodec.MaxPacketSize];
      HoverPreviewPacket original = new() { SimulationTick = TickTwo , SenderPlayerId = ProximityGameState.Player2Id , CellIndex = CellThree };
      HoverPreviewPacket cleared = new() { SimulationTick = TickTwo , SenderPlayerId = ProximityGameState.Player2Id , CellIndex = HoverPreviewPacket.ClearedCellIndex };

      long allocatedBefore = GC.GetAllocatedBytesForCurrentThread();

      bool encoded = ProximityPacketCodec.TryEncodeHoverPreview(in original , buffer , out int bytesWritten);
      ReadOnlySpan<byte> frame = new(buffer , ZeroOffset , bytesWritten);
      bool peeked = ProximityPacketCodec.TryPeekHeader(frame , out PacketHeader header);
      bool decoded = ProximityPacketCodec.TryDecodeHoverPreview(frame , out HoverPreviewPacket result);

      bool encodedClear = ProximityPacketCodec.TryEncodeHoverPreview(in cleared , buffer , out int clearBytesWritten);
      ReadOnlySpan<byte> clearFrame = new(buffer , ZeroOffset , clearBytesWritten);
      bool decodedClear = ProximityPacketCodec.TryDecodeHoverPreview(clearFrame , out HoverPreviewPacket clearResult);

      long allocatedBytes = GC.GetAllocatedBytesForCurrentThread() - allocatedBefore;

      Assert.That(allocatedBytes , Is.EqualTo(ZeroAllocatedBytes));
      Assert.That(encoded , Is.True);
      Assert.That(bytesWritten , Is.EqualTo(ProximityPacketCodec.HoverPreviewPacketSize));
      Assert.That(peeked , Is.True);
      Assert.That(header.ProtocolVersion , Is.EqualTo(PacketHeader.CurrentProtocolVersion));
      Assert.That(header.Type , Is.EqualTo(PacketType.HoverPreview));
      Assert.That(decoded , Is.True);
      Assert.That(result , Is.EqualTo(original));
      Assert.That(encodedClear , Is.True);
      Assert.That(clearBytesWritten , Is.EqualTo(ProximityPacketCodec.HoverPreviewPacketSize));
      Assert.That(decodedClear , Is.True);
      Assert.That(clearResult , Is.EqualTo(cleared));
    }

    [Test]
    public void Codec_RejectsUndersizedBuffersMismatchedTypesBadVersionAndTruncatedPayloads()
    {
      byte[] shortBuffer = new byte[ShortBufferLength];
      byte[] validBuffer = new byte[ProximityPacketCodec.MaxPacketSize];

      CommandPacket command = new() { SequenceNumber = SequenceNumberSeven , Command = new() { CommandId = CommandIdOne , TargetTick = TickZero , PlayerId = ProximityGameState.Player1Id , CellIndex = CellZero , TileValue = TileValueSix } };

      bool encodedIntoShortBuffer = ProximityPacketCodec.TryEncodeCommand(in command , shortBuffer , out int shortWritten);
      Assert.That(encodedIntoShortBuffer , Is.False);
      Assert.That(shortWritten , Is.EqualTo(ZeroBytes));
      Assert.That(ProximityPacketCodec.TryPeekHeader(shortBuffer , out _) , Is.False);
      Assert.That(ProximityPacketCodec.TryPeekHeader(ReadOnlySpan<byte>.Empty , out _) , Is.False);

      Assert.That(ProximityPacketCodec.TryEncodeCommand(in command , validBuffer , out int bytesWritten) , Is.True);

      ReadOnlySpan<byte> validFrame = new(validBuffer , ZeroOffset , bytesWritten);
      Assert.That(ProximityPacketCodec.TryDecodeMatchHandshake(validFrame , out _) , Is.False);
      Assert.That(ProximityPacketCodec.TryDecodeStateHashDigest(validFrame , out _) , Is.False);
      Assert.That(ProximityPacketCodec.TryDecodeSnapshotResync(validFrame , out _) , Is.False);
      Assert.That(ProximityPacketCodec.TryDecodeHoverPreview(validFrame , out _) , Is.False);

      ReadOnlySpan<byte> truncatedFrame = new(validBuffer , ZeroOffset , bytesWritten - TruncatedByteCount);
      Assert.That(ProximityPacketCodec.TryPeekHeader(truncatedFrame , out _) , Is.False);
      Assert.That(ProximityPacketCodec.TryDecodeCommand(truncatedFrame , out _) , Is.False);

      validBuffer[ProtocolVersionByteIndex] = InvalidProtocolVersion;
      ReadOnlySpan<byte> badVersionFrame = new(validBuffer , ZeroOffset , bytesWritten);
      Assert.That(ProximityPacketCodec.TryPeekHeader(badVersionFrame , out _) , Is.False);
      Assert.That(ProximityPacketCodec.TryDecodeCommand(badVersionFrame , out _) , Is.False);
    }

    [Test]
    public void PacketSizes_RespectHeaderAndMaxPacketSizeInvariants()
    {
      Assert.That(ProximityPacketCodec.HeaderSize , Is.EqualTo(ExpectedHeaderByteSize));
      Assert.That(ProximityPacketCodec.MatchHandshakePacketSize , Is.GreaterThan(ProximityPacketCodec.HeaderSize));
      Assert.That(ProximityPacketCodec.CommandPacketSize , Is.GreaterThan(ProximityPacketCodec.HeaderSize));
      Assert.That(ProximityPacketCodec.HoverPreviewPacketSize , Is.GreaterThan(ProximityPacketCodec.HeaderSize));
      Assert.That(ProximityPacketCodec.StateHashDigestPacketSize , Is.GreaterThan(ProximityPacketCodec.HeaderSize));
      Assert.That(ProximityPacketCodec.SnapshotResyncPacketSize , Is.GreaterThan(ProximityPacketCodec.CommandPacketSize));
      Assert.That(ProximityPacketCodec.MaxPacketSize , Is.GreaterThanOrEqualTo(ProximityPacketCodec.SnapshotResyncPacketSize));
      Assert.That(ProximityPacketCodec.MaxPacketSize , Is.GreaterThanOrEqualTo(ProximityPacketCodec.HoverPreviewPacketSize));
    }

    private static ProximityRollbackReconciler CreateProgressedFourPlayerReconciler()
    {
      ProximityRollbackReconciler reconciler = new();
      reconciler.Initialise(TestSeed , ProximityGameState.MaxPlayerCount);

      PlaceTileCommand cmdOne = new() { CommandId = CommandIdOne , TargetTick = TickZero , PlayerId = ProximityGameState.Player1Id , CellIndex = CellZero , TileValue = TileValueSix };
      PlaceTileCommand cmdTwo = new() { CommandId = CommandIdTwo , TargetTick = TickZero , PlayerId = ProximityGameState.Player2Id , CellIndex = CellOne , TileValue = TileValueTen };
      PlaceTileCommand cmdThree = new() { CommandId = CommandIdThree , TargetTick = TickOne , PlayerId = ProximityGameState.Player3Id , CellIndex = CellTwo , TileValue = TileValueFourteen };
      PlaceTileCommand cmdFour = new() { CommandId = CommandIdFour , TargetTick = TickTwo , PlayerId = ProximityGameState.Player4Id , CellIndex = CellThree , TileValue = TileValueEighteen };

      reconciler.TrySubmitCommand(in cmdOne , out _);
      reconciler.TrySubmitCommand(in cmdTwo , out _);
      reconciler.TrySubmitCommand(in cmdThree , out _);
      reconciler.TrySubmitCommand(in cmdFour , out _);

      return reconciler;
    }

    private static void WarmUpJitPaths()
    {
      byte[] buffer = new byte[ProximityPacketCodec.MaxPacketSize];

      MatchHandshakePacket handshake = new() { MatchSeed = TestSeed , PlayerCount = ProximityGameState.MinPlayerCount , AssignedPlayerId = ProximityGameState.Player1Id , HostPlayerId = ProximityGameState.Player1Id };
      ProximityPacketCodec.TryEncodeMatchHandshake(in handshake , buffer , out int handshakeBytes);
      ProximityPacketCodec.TryPeekHeader(new ReadOnlySpan<byte>(buffer , ZeroOffset , handshakeBytes) , out _);
      ProximityPacketCodec.TryDecodeMatchHandshake(new ReadOnlySpan<byte>(buffer , ZeroOffset , handshakeBytes) , out _);

      CommandPacket command = new() { SequenceNumber = SequenceNumberSeven , Command = new() { CommandId = CommandIdOne , TargetTick = TickZero , PlayerId = ProximityGameState.Player1Id , CellIndex = CellZero , TileValue = TileValueSix } };
      ProximityPacketCodec.TryEncodeCommand(in command , buffer , out int commandBytes);
      ProximityPacketCodec.TryDecodeCommand(new ReadOnlySpan<byte>(buffer , ZeroOffset , commandBytes) , out _);

      StateHashDigestPacket digest = new() { SimulationTick = TickOne , StateHash = TestSeed , SenderPlayerId = ProximityGameState.Player1Id };
      ProximityPacketCodec.TryEncodeStateHashDigest(in digest , buffer , out int digestBytes);
      ProximityPacketCodec.TryDecodeStateHashDigest(new ReadOnlySpan<byte>(buffer , ZeroOffset , digestBytes) , out _);

      SnapshotResyncPacket snapshot = new() { AuthoritativeTick = TickZero , StateHash = TestSeed , State = default };
      ProximityPacketCodec.TryEncodeSnapshotResync(in snapshot , buffer , out int snapshotBytes);
      ProximityPacketCodec.TryDecodeSnapshotResync(new ReadOnlySpan<byte>(buffer , ZeroOffset , snapshotBytes) , out _);
      _ = snapshot.State.ComputeStateHash();

      HoverPreviewPacket hover = new() { SimulationTick = TickZero , SenderPlayerId = ProximityGameState.Player1Id , CellIndex = CellZero };
      ProximityPacketCodec.TryEncodeHoverPreview(in hover , buffer , out int hoverBytes);
      ProximityPacketCodec.TryDecodeHoverPreview(new ReadOnlySpan<byte>(buffer , ZeroOffset , hoverBytes) , out _);
    }
  }
}