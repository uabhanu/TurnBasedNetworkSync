namespace Architecture.Core.Reconciliation
{
  using Contracts;
  using System.Collections.Generic;

  /// <summary>
  ///   1. Target Tick (Ascending)
  ///   2. Network Timestamp (Ascending)
  ///   3. Sequence Type Tag (Ascending)
  ///   4. Player/Client ID (Ascending - absolute tie breaker)
  /// </summary>
  public sealed class CommandDeterministicComparer : IComparer<ICommand>
  {
    private const int EqualOrder = 0;
    private const int GreaterThanOrder = 1;
    private const int LessThanOrder = -1;

    public static readonly CommandDeterministicComparer Instance = new();

    public int Compare(ICommand x , ICommand y)
    {
      if(ReferenceEquals(x , y)) { return EqualOrder; }

      if(x is null) { return LessThanOrder; }

      if(y is null) { return GreaterThanOrder; }

      // 1. TickId
      int tickComparison = x.TickId.CompareTo(y.TickId);
      if(tickComparison != EqualOrder) { return tickComparison; }

      // 2. Network Timestamp
      int timestampComparison = x.Timestamp.CompareTo(y.Timestamp);
      if(timestampComparison != EqualOrder) { return timestampComparison; }

      // 3. Sequence Type Tag
      int sequenceTagComparison = x.SequenceTag.CompareTo(y.SequenceTag);
      if(sequenceTagComparison != EqualOrder) { return sequenceTagComparison; }

      // 4. Deterministic Tie-Breaker: PlayerId
      return x.PlayerId.CompareTo(y.PlayerId);
    }
  }
}