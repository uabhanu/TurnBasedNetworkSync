namespace Runtime.Simulation
{
  using Architecture.Contracts;
  using System;

  public sealed class NetworkLatencySimulatorWrapper
  {
    private const int ArrayStartIndex = 0;
    private const int IndexStep = 1;
    private const int ZeroCount = 0;
    private const int ZeroIndex = 0;
    private const long ZeroMilliseconds = 0L;

    private readonly struct DelayedCommandEntry
    {
      public readonly ICommand Command;
      public readonly long DeliverAtTimestamp;

      public DelayedCommandEntry(ICommand command , long deliverAtTimestamp)
      {
        Command = command;
        DeliverAtTimestamp = deliverAtTimestamp;
      }
    }

    private readonly int _bufferCapacity;
    private readonly long _latencyMilliseconds;
    private readonly long _packetDropIntervalMilliseconds;
    private readonly DelayedCommandEntry[] _ringBuffer;

    private int _headIndex;
    private long _lastDropTimestamp;
    private int _queuedCount;
    private int _tailIndex;

    public int QueuedCount => _queuedCount;

    public NetworkLatencySimulatorWrapper(int bufferCapacity , long latencyMilliseconds , long packetDropIntervalMilliseconds)
    {
      if(bufferCapacity <= ZeroCount) { throw new ArgumentOutOfRangeException(nameof(bufferCapacity)); }

      _bufferCapacity = bufferCapacity;
      _latencyMilliseconds = latencyMilliseconds;
      _packetDropIntervalMilliseconds = packetDropIntervalMilliseconds;

      _ringBuffer = new DelayedCommandEntry[bufferCapacity];
      _headIndex = ZeroIndex;
      _tailIndex = ZeroIndex;
      _queuedCount = ZeroCount;
      _lastDropTimestamp = ZeroMilliseconds;
    }

    public bool EnqueuePacket(ICommand command , long currentTimestamp)
    {
      if(command == null) { throw new ArgumentNullException(nameof(command)); }

      // Check packet drop interval condition
      if(_packetDropIntervalMilliseconds > ZeroMilliseconds)
      {
        if(_lastDropTimestamp == ZeroMilliseconds || currentTimestamp - _lastDropTimestamp >= _packetDropIntervalMilliseconds)
        {
          _lastDropTimestamp = currentTimestamp;
          return false; // Packet intentionally dropped
        }
      }

      if(_queuedCount >= _bufferCapacity) { return false; } // Buffer overflow safety: drop packet

      long deliverAt = currentTimestamp + _latencyMilliseconds;
      _ringBuffer[_tailIndex] = new(command , deliverAt);
      _tailIndex = (_tailIndex + IndexStep) % _bufferCapacity;
      _queuedCount++;

      return true;
    }

    public bool TryDequeueReadyPacket(long currentTimestamp , out ICommand readyCommand)
    {
      if(_queuedCount == ZeroCount)
      {
        readyCommand = null;
        return false;
      }

      ref readonly DelayedCommandEntry entry = ref _ringBuffer[_headIndex];
      if(currentTimestamp >= entry.DeliverAtTimestamp)
      {
        readyCommand = entry.Command;
        _ringBuffer[_headIndex] = default;
        _headIndex = (_headIndex + IndexStep) % _bufferCapacity;
        _queuedCount--;
        return true;
      }

      readyCommand = null;
      return false;
    }

    public void Clear()
    {
      Array.Clear(_ringBuffer , ArrayStartIndex , _bufferCapacity);
      _headIndex = ZeroIndex;
      _tailIndex = ZeroIndex;
      _queuedCount = ZeroCount;
      _lastDropTimestamp = ZeroMilliseconds;
    }
  }
}