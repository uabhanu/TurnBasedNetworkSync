namespace Runtime.Lobby
{
  using System;
  using System.Runtime.InteropServices;

  [StructLayout(LayoutKind.Sequential , Pack = 1)]
  public struct SessionLifecycleMetrics : IEquatable<SessionLifecycleMetrics>
  {
    public SessionLifecycleState State;
    public LobbyErrorCode LastError;
    public uint PauseCount;
    public uint ResumeCount;
    public uint DisconnectCount;
    public uint ReconnectAttemptCount;
    public uint ReconnectSuccessCount;
    public uint ResyncRequestCount;
    public uint ResyncCompletedCount;

    public readonly bool Equals(SessionLifecycleMetrics other) => State == other.State && LastError == other.LastError && PauseCount == other.PauseCount && ResumeCount == other.ResumeCount && DisconnectCount == other.DisconnectCount && ReconnectAttemptCount == other.ReconnectAttemptCount && ReconnectSuccessCount == other.ReconnectSuccessCount && ResyncRequestCount == other.ResyncRequestCount && ResyncCompletedCount == other.ResyncCompletedCount;

    public readonly override bool Equals(object obj) => obj is SessionLifecycleMetrics other && Equals(other);

    public readonly override int GetHashCode()
    {
      HashCode hash = new();
      hash.Add(State);
      hash.Add(LastError);
      hash.Add(PauseCount);
      hash.Add(ResumeCount);
      hash.Add(DisconnectCount);
      hash.Add(ReconnectAttemptCount);
      hash.Add(ReconnectSuccessCount);
      hash.Add(ResyncRequestCount);
      hash.Add(ResyncCompletedCount);
      return hash.ToHashCode();
    }

    public static bool operator ==(SessionLifecycleMetrics left , SessionLifecycleMetrics right) => left.Equals(right);

    public static bool operator !=(SessionLifecycleMetrics left , SessionLifecycleMetrics right) => !left.Equals(right);
  }
}