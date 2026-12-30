namespace Runtime.State
{
  using System;
  using System.Runtime.InteropServices;

  [StructLayout(LayoutKind.Sequential , Pack = 1)]
  public struct MatchRulesConfig : IEquatable<MatchRulesConfig>
  {
    private const byte RoundUpPadding = 7;
    private const byte ZeroHoles = 0;

    public const byte HoleCountStep = 8;
    public const byte MaxAllowedHoleCount = 72;

    public MatchRuleFlags RuleFlags;
    public byte MinHoleCount;
    public byte MaxHoleCount;

    public readonly bool IsRandomTurnsEnabled => (RuleFlags & MatchRuleFlags.RandomTurns) != MatchRuleFlags.None;
    public readonly bool IsHolesEnabled => (RuleFlags & MatchRuleFlags.HolesEnabled) != MatchRuleFlags.None;

    public static MatchRulesConfig Standard => default;

    public static MatchRulesConfig Create(bool randomTurns , bool enableHoles , byte minHoleCount = ZeroHoles , byte maxHoleCount = ZeroHoles)
    {
      MatchRuleFlags flags = MatchRuleFlags.None;
      if(randomTurns) { flags |= MatchRuleFlags.RandomTurns; }

      if(enableHoles) { flags |= MatchRuleFlags.HolesEnabled; }

      MatchRulesConfig config = new() { RuleFlags = flags , MinHoleCount = minHoleCount , MaxHoleCount = maxHoleCount };

      return config.Sanitised();
    }

    public static MatchRulesConfig FromHandshake(MatchRuleFlags ruleFlags , byte minHoleCount , byte maxHoleCount)
    {
      MatchRulesConfig config = new() { RuleFlags = ruleFlags & MatchRuleFlags.AllValid , MinHoleCount = minHoleCount , MaxHoleCount = maxHoleCount };

      return config.Sanitised();
    }

    public static bool IsValidHoleBounds(byte minHoleCount , byte maxHoleCount) { return minHoleCount <= MaxAllowedHoleCount && maxHoleCount <= MaxAllowedHoleCount && minHoleCount % HoleCountStep == ZeroHoles && maxHoleCount % HoleCountStep == ZeroHoles && minHoleCount <= maxHoleCount; }

    public readonly MatchRulesConfig Sanitised()
    {
      MatchRuleFlags cleanFlags = RuleFlags & MatchRuleFlags.AllValid;
      if((cleanFlags & MatchRuleFlags.HolesEnabled) == MatchRuleFlags.None) { return new() { RuleFlags = cleanFlags , MinHoleCount = ZeroHoles , MaxHoleCount = ZeroHoles }; }

      byte clampedMin = MinHoleCount > MaxAllowedHoleCount ? MaxAllowedHoleCount : MinHoleCount;
      byte clampedMax = MaxHoleCount > MaxAllowedHoleCount ? MaxAllowedHoleCount : MaxHoleCount;

      byte snappedMin = (byte)(((clampedMin + RoundUpPadding) / HoleCountStep) * HoleCountStep);
      if(snappedMin > MaxAllowedHoleCount) { snappedMin = MaxAllowedHoleCount; }

      byte snappedMax = (byte)((clampedMax / HoleCountStep) * HoleCountStep);
      if(snappedMax < snappedMin) { snappedMax = snappedMin; }

      return new() { RuleFlags = cleanFlags , MinHoleCount = snappedMin , MaxHoleCount = snappedMax };
    }

    public readonly bool Equals(MatchRulesConfig other) => RuleFlags == other.RuleFlags && MinHoleCount == other.MinHoleCount && MaxHoleCount == other.MaxHoleCount;

    public readonly override bool Equals(object obj) => obj is MatchRulesConfig other && Equals(other);

    public readonly override int GetHashCode() => HashCode.Combine(RuleFlags , MinHoleCount , MaxHoleCount);

    public static bool operator ==(MatchRulesConfig left , MatchRulesConfig right) => left.Equals(right);

    public static bool operator !=(MatchRulesConfig left , MatchRulesConfig right) => !left.Equals(right);
  }
}