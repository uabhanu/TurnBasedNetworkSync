namespace Tests
{
  using Architecture;
  using Architecture.Contracts;
  using NUnit.Framework;
  using System;

  [TestFixture]
  public sealed class CommandProcessorTests
  {
    private const int CommandBatchSize = 3;
    private const byte DefaultPlayerId = 0;
    private const int DefaultSequenceTag = 0;
    private const int DefaultTickId = 1;
    private const long DefaultTimestamp = 0L;
    private const int EmptyQueueCount = 0;
    private const int IncrementStep = 1;
    private const int InitialContextValue = 0;
    private const int SingleCommandCount = 1;
    private const int StartIndex = 0;

    private sealed class MockGameStateContext : IGameStateContext
    {
      public int Value{get; set;}
    }

    private sealed class MockIncrementCommand : ICommand
    {
      public CommandTypeId CommandTypeId => CommandTypeId.MockIncrement;
      public byte PlayerId{get;}
      public int SequenceTag{get;}
      public int TickId{get;}
      public long Timestamp{get;}

      public MockIncrementCommand(byte playerId = DefaultPlayerId , int tickId = DefaultTickId)
      {
        PlayerId = playerId;
        SequenceTag = DefaultSequenceTag;
        TickId = tickId;
        Timestamp = DefaultTimestamp;
      }

      public void Execute(IGameStateContext context)
      {
        if(context is MockGameStateContext mockContext) { mockContext.Value += IncrementStep; }
      }

      public byte[] Serialize() => Array.Empty<byte>();
    }

    [Test]
    public void ProcessNext_ExecutesQueuedCommand_AndDecrementsCount()
    {
      MockGameStateContext context = new() { Value = InitialContextValue };
      CommandProcessor processor = new(context);
      MockIncrementCommand command = new();

      processor.Enqueue(command);
      Assert.AreEqual(SingleCommandCount , processor.QueuedCount);

      bool executed = processor.ProcessNext();

      Assert.IsTrue(executed);
      Assert.AreEqual(EmptyQueueCount , processor.QueuedCount);
      Assert.AreEqual(InitialContextValue + IncrementStep , context.Value);
    }

    [Test]
    public void ProcessAll_ExecutesAllQueuedCommands()
    {
      MockGameStateContext context = new() { Value = InitialContextValue };
      CommandProcessor processor = new(context);

      for(int i = StartIndex ; i < CommandBatchSize ; i++) { processor.Enqueue(new MockIncrementCommand()); }

      int processed = processor.ProcessAll();

      Assert.AreEqual(CommandBatchSize , processed);
      Assert.AreEqual(EmptyQueueCount , processor.QueuedCount);
      Assert.AreEqual(InitialContextValue + CommandBatchSize , context.Value);
    }
  }
}