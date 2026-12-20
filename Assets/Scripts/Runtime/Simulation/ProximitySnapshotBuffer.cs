namespace Runtime.Simulation
{
  using State;
  using System;

  public sealed class ProximitySnapshotBuffer
  {
    private const int CountStep = 1;
    private const uint InitialTick = 0u;
    private const string InvalidCapacityMessage = "Snapshot buffer capacity must be at least one.";
    private const int MinCapacity = 1;
    private const int ZeroCount = 0;
    private const int ZeroIndex = 0;

    private readonly int _capacity;
    private readonly bool[] _occupied;
    private readonly ProximityGameState[] _states;
    private readonly uint[] _ticks;

    private int _count;
    private uint _latestTick;

    public int Capacity => _capacity;
    public int Count => _count;
    public uint LatestTick => _latestTick;

    public ProximitySnapshotBuffer(int capacity)
    {
      if(capacity < MinCapacity) { throw new ArgumentOutOfRangeException(nameof(capacity) , InvalidCapacityMessage); }

      _capacity = capacity;
      _states = new ProximityGameState[capacity];
      _ticks = new uint[capacity];
      _occupied = new bool[capacity];
      _count = ZeroCount;
      _latestTick = InitialTick;
    }

    public void RecordSnapshot(uint tick , in ProximityGameState state)
    {
      int slot = (int)(tick % (uint)_capacity);

      if(!_occupied[slot]) { _count += CountStep; }

      _states[slot] = state;
      _ticks[slot] = tick;
      _occupied[slot] = true;

      if(tick > _latestTick) { _latestTick = tick; }
    }

    public bool TryGetSnapshot(uint tick , out ProximityGameState state)
    {
      if(_count == ZeroCount || tick > _latestTick)
      {
        state = default;
        return false;
      }

      int slot = (int)(tick % (uint)_capacity);

      if(_occupied[slot] && _ticks[slot] == tick)
      {
        state = _states[slot];
        return true;
      }

      state = default;
      return false;
    }

    public void TruncateAfter(uint maxTick)
    {
      uint highestRemainingTick = InitialTick;

      for(int i = ZeroIndex ; i < _capacity ; i++)
      {
        if(!_occupied[i]) { continue; }

        if(_ticks[i] > maxTick)
        {
          _occupied[i] = false;
          _ticks[i] = InitialTick;
          _states[i] = default;
          _count -= CountStep;
        }
        else if(_ticks[i] > highestRemainingTick) { highestRemainingTick = _ticks[i]; }
      }

      _latestTick = highestRemainingTick;
    }

    public void Clear()
    {
      Array.Clear(_states , ZeroIndex , _capacity);
      Array.Clear(_ticks , ZeroIndex , _capacity);
      Array.Clear(_occupied , ZeroIndex , _capacity);
      _count = ZeroCount;
      _latestTick = InitialTick;
    }
  }
}