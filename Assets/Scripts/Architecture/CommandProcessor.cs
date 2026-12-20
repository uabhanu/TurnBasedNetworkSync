namespace Architecture
{
  using Contracts;
  using System;
  using System.Collections.Generic;

  public sealed class CommandProcessor
  {
    private const int ZeroCount = 0;

    private readonly Queue<ICommand> _commandQueue;
    private readonly IGameStateContext _context;

    public int QueuedCount => _commandQueue.Count;

    public CommandProcessor(IGameStateContext context)
    {
      _commandQueue = new();
      _context = context ?? throw new ArgumentNullException(nameof(context));
    }

    public void Enqueue(ICommand command)
    {
      if(command == null) { throw new ArgumentNullException(nameof(command)); }

      _commandQueue.Enqueue(command);
    }

    public bool ProcessNext()
    {
      if(_commandQueue.Count == ZeroCount) { return false; }

      ICommand command = _commandQueue.Dequeue();
      command.Execute(_context);
      return true;
    }

    public int ProcessAll()
    {
      int processedCount = ZeroCount;

      while(_commandQueue.Count > ZeroCount)
      {
        ICommand command = _commandQueue.Dequeue();
        command.Execute(_context);
        processedCount++;
      }

      return processedCount;
    }

    public void Clear() { _commandQueue.Clear(); }
  }
}