namespace Tests.Editor.Reconciliation
{
  using Architecture.Contracts;
  using Architecture.Core.Reconciliation;
  using NUnit.Framework;
  using System;
  using System.Collections.Generic;

  [TestFixture]
  public sealed class CommandSortingTests
  {
    private const int EarlyTickId = 2;
    private const long EarlyTimestamp = 100L;
    private const int FirstIndex = 0;
    private const int HighSequenceTag = 99;
    private const int LateTickId = 10;
    private const long LateTimestamp = 2000L;
    private const int LowSequenceTag = 10;
    private const long MidTimestamp = 500L;
    private const byte Player1Id = 1;
    private const byte Player2Id = 2;
    private const int SecondIndex = 1;
    private const int SharedSequenceTag = 1;
    private const int SharedTickId = 5;
    private const long SharedTimestamp = 1000L;

    private sealed class TestCommand : ICommand
    {
      public CommandTypeId CommandTypeId{get; set;} = default;
      public byte PlayerId{get; set;}
      public int SequenceTag{get; set;}
      public int TickId{get; set;}
      public long Timestamp{get; set;}

      public void Execute(IGameStateContext context) {}

      public byte[] Serialize() { return Array.Empty<byte>(); }
    }

    [Test]
    public void Sort_OrdersByTickId_Ascending()
    {
      TestCommand cmdLate = new() { TickId = LateTickId , Timestamp = EarlyTimestamp , PlayerId = Player1Id };
      TestCommand cmdEarly = new() { TickId = EarlyTickId , Timestamp = MidTimestamp , PlayerId = Player2Id };

      List<ICommand> list = new() { cmdLate , cmdEarly };
      CommandSorter.SortInPlace(list);

      Assert.AreEqual(EarlyTickId , list[FirstIndex].TickId);
      Assert.AreEqual(LateTickId , list[SecondIndex].TickId);
    }

    [Test]
    public void Sort_SameTick_OrdersByNetworkTimestamp_Ascending()
    {
      TestCommand cmdLateNetwork = new() { TickId = SharedTickId , Timestamp = LateTimestamp , PlayerId = Player1Id };
      TestCommand cmdEarlyNetwork = new() { TickId = SharedTickId , Timestamp = SharedTimestamp , PlayerId = Player2Id };

      List<ICommand> list = new() { cmdLateNetwork , cmdEarlyNetwork };
      CommandSorter.SortInPlace(list);

      Assert.AreEqual(SharedTimestamp , list[FirstIndex].Timestamp);
      Assert.AreEqual(LateTimestamp , list[SecondIndex].Timestamp);
    }

    [Test]
    public void Sort_SameTickAndTimestamp_OrdersBySequenceTag_Ascending()
    {
      TestCommand cmdHighTag = new() { TickId = SharedTickId , Timestamp = SharedTimestamp , SequenceTag = HighSequenceTag , PlayerId = Player1Id };
      TestCommand cmdLowTag = new() { TickId = SharedTickId , Timestamp = SharedTimestamp , SequenceTag = LowSequenceTag , PlayerId = Player2Id };

      List<ICommand> list = new() { cmdHighTag , cmdLowTag };
      CommandSorter.SortInPlace(list);

      Assert.AreEqual(LowSequenceTag , list[FirstIndex].SequenceTag);
      Assert.AreEqual(HighSequenceTag , list[SecondIndex].SequenceTag);
    }

    [Test]
    public void Sort_SameTickTimestampAndSequenceTag_ResolvesByPlayerId_TieBreaker()
    {
      TestCommand cmdPlayer2 = new() { TickId = SharedTickId , Timestamp = SharedTimestamp , SequenceTag = SharedSequenceTag , PlayerId = Player2Id };
      TestCommand cmdPlayer1 = new() { TickId = SharedTickId , Timestamp = SharedTimestamp , SequenceTag = SharedSequenceTag , PlayerId = Player1Id };

      List<ICommand> list = new() { cmdPlayer2 , cmdPlayer1 };
      CommandSorter.SortInPlace(list);

      Assert.AreEqual(Player1Id , list[FirstIndex].PlayerId);
      Assert.AreEqual(Player2Id , list[SecondIndex].PlayerId);
    }
  }
}