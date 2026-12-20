namespace Runtime.Simulation
{
  using Commands;
  using System;

  public sealed class ProximityCommandLog
  {
    public const uint UnexecutedTick = uint.MaxValue;

    private const int EqualOrder = 0;
    private const string InvalidCapacityMessage = "Command log capacity must be at least one.";
    private const int MinCapacity = 1;
    private const int StepOne = 1;
    private const int ZeroCount = 0;
    private const int ZeroIndex = 0;

    private readonly uint[] _appliedAtTicks;
    private readonly int _capacity;
    private readonly PlaceTileCommand[] _commands;

    private int _count;

    public int Capacity => _capacity;
    public int Count => _count;
    public bool IsFull => _count >= _capacity;

    public ProximityCommandLog(int capacity)
    {
      if(capacity < MinCapacity) { throw new ArgumentOutOfRangeException(nameof(capacity) , InvalidCapacityMessage); }

      _capacity = capacity;
      _commands = new PlaceTileCommand[capacity];
      _appliedAtTicks = new uint[capacity];
      _count = ZeroCount;
    }

    public bool Contains(uint commandId , byte playerId)
    {
      for(int i = ZeroIndex ; i < _count ; i++)
      {
        if(_commands[i].CommandId == commandId && _commands[i].PlayerId == playerId) { return true; }
      }

      return false;
    }

    public int FindInsertionIndex(in PlaceTileCommand command)
    {
      for(int i = ZeroIndex ; i < _count ; i++)
      {
        if(CompareCommands(in _commands[i] , in command) > EqualOrder) { return i; }
      }

      return _count;
    }

    public bool TryInsertAt(int index , in PlaceTileCommand command)
    {
      if(_count >= _capacity || index < ZeroIndex || index > _count) { return false; }

      for(int i = _count ; i > index ; i--)
      {
        _commands[i] = _commands[i - StepOne];
        _appliedAtTicks[i] = _appliedAtTicks[i - StepOne];
      }

      _commands[index] = command;
      _appliedAtTicks[index] = UnexecutedTick;
      _count += StepOne;
      return true;
    }

    public ref readonly PlaceTileCommand GetAt(int index) { return ref _commands[index]; }

    public uint GetAppliedAtTick(int index) { return _appliedAtTicks[index]; }

    public void SetAppliedAtTick(int index , uint tick) { _appliedAtTicks[index] = tick; }

    public void ResetAppliedTicksFrom(int startIndex)
    {
      int clampedStart = startIndex < ZeroIndex ? ZeroIndex : startIndex;

      for(int i = clampedStart ; i < _count ; i++) { _appliedAtTicks[i] = UnexecutedTick; }
    }

    public void Clear()
    {
      if(_count == ZeroCount) { return; }

      Array.Clear(_commands , ZeroIndex , _count);
      Array.Clear(_appliedAtTicks , ZeroIndex , _count);
      _count = ZeroCount;
    }

    private static int CompareCommands(in PlaceTileCommand left , in PlaceTileCommand right)
    {
      int tickComparison = left.TargetTick.CompareTo(right.TargetTick);
      if(tickComparison != EqualOrder) { return tickComparison; }

      int idComparison = left.CommandId.CompareTo(right.CommandId);
      if(idComparison != EqualOrder) { return idComparison; }

      int playerComparison = left.PlayerId.CompareTo(right.PlayerId);
      if(playerComparison != EqualOrder) { return playerComparison; }

      return left.CellIndex.CompareTo(right.CellIndex);
    }
  }
}