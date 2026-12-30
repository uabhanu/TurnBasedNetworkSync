namespace Tests.Editor.Transport
{
  using Runtime.State;
  using Runtime.Transport;
  using System;

  internal sealed class ImpairedVirtualTransportHub
  {
    private const uint DuplicateTickDelay = 1u;
    private const uint FallbackRngSeed = 0x9E3779B9u;
    private const int InvalidSlotIndex = -1;
    private const uint JitterRangePadding = 1u;
    private const int MaxInFlightPackets = 512;
    private const byte PeerIdIndexOffset = 1;
    private const int StartIndex = 0;
    private const int StepOne = 1;
    private const uint TickIncrement = 1u;
    private const int XorShiftA = 13;
    private const int XorShiftB = 17;
    private const int XorShiftC = 5;
    private const int ZeroCount = 0;
    private const uint ZeroTick = 0u;

    private readonly ImpairedVirtualNetworkTransport[] _endpoints;
    private readonly uint[] _inFlightDeliveryTicks;
    private readonly int[] _inFlightLengths;
    private readonly bool[] _inFlightOccupied;
    private readonly byte[] _inFlightSenders;
    private readonly byte[] _inFlightStorage;
    private readonly byte[] _inFlightTargets;
    private readonly int _maxPacketSize;
    private readonly int[] _pendingSurgicalDrops;

    private uint _currentTick;
    private int _inFlightCount;
    private NetworkImpairmentProfile _profile;
    private int _reliableCounter;
    private uint _rngState;
    private int _totalDeliveredCount;
    private int _totalDroppedCount;
    private int _totalDuplicatedCount;
    private int _totalSentCount;
    private int _unreliableCounter;

    public uint CurrentTick => _currentTick;
    public int InFlightCount => _inFlightCount;
    public int TotalSentCount => _totalSentCount;
    public int TotalDeliveredCount => _totalDeliveredCount;
    public int TotalDroppedCount => _totalDroppedCount;
    public int TotalDuplicatedCount => _totalDuplicatedCount;

    public ImpairedVirtualTransportHub(NetworkImpairmentProfile profile)
    {
      _profile = profile;
      _maxPacketSize = ProximityPacketCodec.MaxPacketSize;
      _rngState = profile.RngSeed == ZeroTick ? FallbackRngSeed : profile.RngSeed;
      _endpoints = new ImpairedVirtualNetworkTransport[ProximityGameState.MaxPlayerCount];
      _pendingSurgicalDrops = new int[ProximityGameState.MaxPlayerCount];
      _inFlightStorage = new byte[MaxInFlightPackets * _maxPacketSize];
      _inFlightLengths = new int[MaxInFlightPackets];
      _inFlightSenders = new byte[MaxInFlightPackets];
      _inFlightTargets = new byte[MaxInFlightPackets];
      _inFlightDeliveryTicks = new uint[MaxInFlightPackets];
      _inFlightOccupied = new bool[MaxInFlightPackets];
    }

    public ImpairedVirtualNetworkTransport RegisterPeer(byte peerId , int queueCapacity = ImpairedVirtualNetworkTransport.DefaultQueueCapacity)
    {
      if(peerId < ProximityGameState.Player1Id || peerId > ProximityGameState.MaxPlayerCount) { throw new ArgumentOutOfRangeException(nameof(peerId)); }

      ImpairedVirtualNetworkTransport endpoint = new(this , peerId , _maxPacketSize , queueCapacity);
      _endpoints[peerId - PeerIdIndexOffset] = endpoint;
      return endpoint;
    }

    public void SetProfile(NetworkImpairmentProfile profile)
    {
      _profile = profile;
      _rngState = profile.RngSeed == ZeroTick ? FallbackRngSeed : profile.RngSeed;
    }

    public void SetPeerConnected(byte peerId , bool isConnected)
    {
      if(peerId < ProximityGameState.Player1Id || peerId > ProximityGameState.MaxPlayerCount) { return; }

      _endpoints[peerId - PeerIdIndexOffset]?.SetConnected(isConnected);
    }

    public void DropNextPacketForTarget(byte targetPeerId)
    {
      if(targetPeerId < ProximityGameState.Player1Id || targetPeerId > ProximityGameState.MaxPlayerCount) { return; }

      _pendingSurgicalDrops[targetPeerId - PeerIdIndexOffset] += StepOne;
    }

    public void AdvanceTick()
    {
      _currentTick += TickIncrement;

      for(int i = StartIndex ; i < MaxInFlightPackets ; i++)
      {
        if(!_inFlightOccupied[i] || _inFlightDeliveryTicks[i] > _currentTick) { continue; }

        byte targetPeerId = _inFlightTargets[i];
        byte senderPeerId = _inFlightSenders[i];
        int length = _inFlightLengths[i];
        int storageOffset = i * _maxPacketSize;

        ImpairedVirtualNetworkTransport target = _endpoints[targetPeerId - PeerIdIndexOffset];
        if(target != null && target.IsConnected)
        {
          if(target.TryEnqueueInbound(senderPeerId , new ReadOnlySpan<byte>(_inFlightStorage , storageOffset , length))) { _totalDeliveredCount += StepOne; }
        }

        _inFlightOccupied[i] = false;
        _inFlightCount -= StepOne;
      }
    }

    internal bool TryRouteUnicast(byte senderPeerId , byte targetPeerId , ReadOnlySpan<byte> payload , TransportDeliveryMode deliveryMode)
    {
      if(targetPeerId < ProximityGameState.Player1Id || targetPeerId > ProximityGameState.MaxPlayerCount || targetPeerId == senderPeerId) { return false; }

      ImpairedVirtualNetworkTransport target = _endpoints[targetPeerId - PeerIdIndexOffset];
      if(target == null || !target.IsConnected) { return false; }

      return SchedulePacket(senderPeerId , targetPeerId , payload , deliveryMode);
    }

    internal bool TryRouteBroadcast(byte senderPeerId , ReadOnlySpan<byte> payload , TransportDeliveryMode deliveryMode)
    {
      bool routedToAny = false;
      bool allSucceeded = true;

      for(byte targetPeerId = ProximityGameState.Player1Id ; targetPeerId <= ProximityGameState.MaxPlayerCount ; targetPeerId += PeerIdIndexOffset)
      {
        if(targetPeerId == senderPeerId) { continue; }

        ImpairedVirtualNetworkTransport target = _endpoints[targetPeerId - PeerIdIndexOffset];
        if(target == null || !target.IsConnected) { continue; }

        bool scheduled = SchedulePacket(senderPeerId , targetPeerId , payload , deliveryMode);
        routedToAny = routedToAny || scheduled;
        allSucceeded = allSucceeded && scheduled;
      }

      return routedToAny && allSucceeded;
    }

    private bool SchedulePacket(byte senderPeerId , byte targetPeerId , ReadOnlySpan<byte> payload , TransportDeliveryMode deliveryMode)
    {
      _totalSentCount += StepOne;

      int targetIndex = targetPeerId - PeerIdIndexOffset;
      if(_pendingSurgicalDrops[targetIndex] > ZeroCount)
      {
        _pendingSurgicalDrops[targetIndex] -= StepOne;
        _totalDroppedCount += StepOne;
        return true;
      }

      if(ShouldDropByPolicy(deliveryMode))
      {
        _totalDroppedCount += StepOne;
        return true;
      }

      uint jitter = _profile.MaxJitterTicks > ZeroCount ? NextRandom() % ((uint)_profile.MaxJitterTicks + JitterRangePadding) : ZeroTick;
      uint baseLatency = _profile.BaseLatencyTicks > ZeroCount ? (uint)_profile.BaseLatencyTicks : ZeroTick;
      uint deliveryTick = _currentTick + baseLatency + jitter;

      if(deliveryTick == _currentTick)
      {
        ImpairedVirtualNetworkTransport immediateTarget = _endpoints[targetIndex];
        if(immediateTarget == null || !immediateTarget.TryEnqueueInbound(senderPeerId , payload)) { return false; }

        _totalDeliveredCount += StepOne;

        if(_profile.DuplicateEveryNthPacket > ZeroCount && _totalSentCount % _profile.DuplicateEveryNthPacket == ZeroCount)
        {
          if(TryStoreInFlight(senderPeerId , targetPeerId , payload , _currentTick + DuplicateTickDelay)) { _totalDuplicatedCount += StepOne; }
        }

        return true;
      }

      if(!TryStoreInFlight(senderPeerId , targetPeerId , payload , deliveryTick)) { return false; }

      if(_profile.DuplicateEveryNthPacket > ZeroCount && _totalSentCount % _profile.DuplicateEveryNthPacket == ZeroCount)
      {
        if(TryStoreInFlight(senderPeerId , targetPeerId , payload , deliveryTick + DuplicateTickDelay)) { _totalDuplicatedCount += StepOne; }
      }

      return true;
    }

    private bool ShouldDropByPolicy(TransportDeliveryMode deliveryMode)
    {
      if(deliveryMode == TransportDeliveryMode.Unreliable)
      {
        _unreliableCounter += StepOne;
        return _profile.DropEveryNthUnreliable > ZeroCount && _unreliableCounter % _profile.DropEveryNthUnreliable == ZeroCount;
      }

      _reliableCounter += StepOne;
      return _profile.DropEveryNthReliable > ZeroCount && _reliableCounter % _profile.DropEveryNthReliable == ZeroCount;
    }

    private bool TryStoreInFlight(byte senderPeerId , byte targetPeerId , ReadOnlySpan<byte> payload , uint deliveryTick)
    {
      int slotIndex = FindFreeSlot();
      if(slotIndex == InvalidSlotIndex) { return false; }

      int storageOffset = slotIndex * _maxPacketSize;
      payload.CopyTo(new Span<byte>(_inFlightStorage , storageOffset , payload.Length));
      _inFlightLengths[slotIndex] = payload.Length;
      _inFlightSenders[slotIndex] = senderPeerId;
      _inFlightTargets[slotIndex] = targetPeerId;
      _inFlightDeliveryTicks[slotIndex] = deliveryTick;
      _inFlightOccupied[slotIndex] = true;
      _inFlightCount += StepOne;
      return true;
    }

    private int FindFreeSlot()
    {
      for(int i = StartIndex ; i < MaxInFlightPackets ; i++)
      {
        if(!_inFlightOccupied[i]) { return i; }
      }

      return InvalidSlotIndex;
    }

    private uint NextRandom()
    {
      uint x = _rngState;
      x ^= x << XorShiftA;
      x ^= x >> XorShiftB;
      x ^= x << XorShiftC;
      _rngState = x;
      return x;
    }
  }
}