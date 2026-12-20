namespace Architecture.Core.Reconciliation
{
  using Contracts;
  using System;

  /// <summary>
  ///   High-performance, zero-allocation ring buffer snapshot logger for tracking structural rollback frames.
  /// </summary>
  public sealed class StateSnapshotBuffer : IStateSnapshotBuffer
  {
    private const int ArrayStartIndex = 0;
    private const uint InitialTick = 0;
    private const string InvalidCapacityMessage = "Capacity must be greater than zero.";
    private const int ZeroCount = 0;

    private readonly StateSnapshotFrame[] _buffer;
    private readonly int _capacity;

    private int _count;
    private uint _latestTick;

    public int Capacity => _capacity;
    public int Count => _count;
    public uint LatestTick => _latestTick;

    public StateSnapshotBuffer(int capacity)
    {
      if(capacity <= ZeroCount) { throw new ArgumentOutOfRangeException(nameof(capacity) , InvalidCapacityMessage); }

      _capacity = capacity;
      _buffer = new StateSnapshotFrame[capacity];
      _count = ZeroCount;
      _latestTick = InitialTick;
    }

    public void RecordSnapshot(uint tick , NetworkStateDelta delta , long timestamp)
    {
      int index = (int)(tick % (uint)_capacity);
      _buffer[index] = new(delta , tick , timestamp);

      if(_count < _capacity) { _count++; }

      if(tick > _latestTick) { _latestTick = tick; }
    }

    public bool TryGetSnapshot(uint tick , out StateSnapshotFrame frame)
    {
      int index = (int)(tick % (uint)_capacity);
      StateSnapshotFrame candidate = _buffer[index];

      if(candidate.Tick == tick && _count > ZeroCount)
      {
        frame = candidate;
        return true;
      }

      frame = default;
      return false;
    }

    public void Clear()
    {
      Array.Clear(_buffer , ArrayStartIndex , _capacity);
      _count = ZeroCount;
      _latestTick = InitialTick;
    }
  }
}