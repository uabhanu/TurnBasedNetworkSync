namespace Runtime.State
{
  using System;

  [Flags]
  public enum MatchRuleFlags : byte
  {
    None = 0 ,
    RandomTurns = 1 << 0 ,
    HolesEnabled = 1 << 1 ,
    AllValid = RandomTurns | HolesEnabled
  }
}