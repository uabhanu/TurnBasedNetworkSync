namespace Runtime.Lobby
{
  using System;

  public struct ReconnectPolicy : IEquatable<ReconnectPolicy>
  {
    private const float BackoffMultiplier = 2.0f;
    private const float DefaultInitialRetryDelay = 0.5f;
    private const int DefaultMaxReconnectAttempts = 8;
    private const int DefaultMaxResyncRequests = 5;
    private const float DefaultMaxRetryDelay = 8.0f;
    private const float DefaultResyncRetryInterval = 1.5f;
    private const float DefaultSeatReclaimTimeout = 5.0f;
    private const int MaxShiftExponent = 10;
    private const int MinPositiveCount = 1;
    private const float MinPositiveDelay = 0.05f;
    private const int StartAttempt = 0;

    public float InitialRetryDelaySeconds;
    public float MaxRetryDelaySeconds;
    public int MaxReconnectAttempts;
    public float SeatReclaimTimeoutSeconds;
    public float ResyncRetryIntervalSeconds;
    public int MaxResyncRequests;

    public static ReconnectPolicy Default => new() { InitialRetryDelaySeconds = DefaultInitialRetryDelay , MaxRetryDelaySeconds = DefaultMaxRetryDelay , MaxReconnectAttempts = DefaultMaxReconnectAttempts , SeatReclaimTimeoutSeconds = DefaultSeatReclaimTimeout , ResyncRetryIntervalSeconds = DefaultResyncRetryInterval , MaxResyncRequests = DefaultMaxResyncRequests };

    public readonly ReconnectPolicy Sanitised()
    {
      float initialDelay = InitialRetryDelaySeconds < MinPositiveDelay ? DefaultInitialRetryDelay : InitialRetryDelaySeconds;
      float maxDelay = MaxRetryDelaySeconds < initialDelay ? initialDelay : MaxRetryDelaySeconds;
      int maxAttempts = MaxReconnectAttempts < MinPositiveCount ? DefaultMaxReconnectAttempts : MaxReconnectAttempts;
      float reclaimTimeout = SeatReclaimTimeoutSeconds < MinPositiveDelay ? DefaultSeatReclaimTimeout : SeatReclaimTimeoutSeconds;
      float resyncInterval = ResyncRetryIntervalSeconds < MinPositiveDelay ? DefaultResyncRetryInterval : ResyncRetryIntervalSeconds;
      int maxResync = MaxResyncRequests < MinPositiveCount ? DefaultMaxResyncRequests : MaxResyncRequests;

      return new() { InitialRetryDelaySeconds = initialDelay , MaxRetryDelaySeconds = maxDelay , MaxReconnectAttempts = maxAttempts , SeatReclaimTimeoutSeconds = reclaimTimeout , ResyncRetryIntervalSeconds = resyncInterval , MaxResyncRequests = maxResync };
    }

    public readonly float ComputeBackoffDelay(int attemptIndex)
    {
      float initialDelay = InitialRetryDelaySeconds < MinPositiveDelay ? DefaultInitialRetryDelay : InitialRetryDelaySeconds;
      float maxDelay = MaxRetryDelaySeconds < initialDelay ? initialDelay : MaxRetryDelaySeconds;

      if(attemptIndex <= StartAttempt) { return initialDelay; }

      int clampedExponent = attemptIndex > MaxShiftExponent ? MaxShiftExponent : attemptIndex;
      float delay = initialDelay;

      for(int i = StartAttempt ; i < clampedExponent ; i++)
      {
        delay *= BackoffMultiplier;
        if(delay >= maxDelay) { return maxDelay; }
      }

      return delay > maxDelay ? maxDelay : delay;
    }

    public readonly bool Equals(ReconnectPolicy other) => InitialRetryDelaySeconds.Equals(other.InitialRetryDelaySeconds) && MaxRetryDelaySeconds.Equals(other.MaxRetryDelaySeconds) && MaxReconnectAttempts == other.MaxReconnectAttempts && SeatReclaimTimeoutSeconds.Equals(other.SeatReclaimTimeoutSeconds) && ResyncRetryIntervalSeconds.Equals(other.ResyncRetryIntervalSeconds) && MaxResyncRequests == other.MaxResyncRequests;

    public readonly override bool Equals(object obj) => obj is ReconnectPolicy other && Equals(other);

    public readonly override int GetHashCode() => HashCode.Combine(InitialRetryDelaySeconds , MaxRetryDelaySeconds , MaxReconnectAttempts , SeatReclaimTimeoutSeconds , ResyncRetryIntervalSeconds , MaxResyncRequests);

    public static bool operator ==(ReconnectPolicy left , ReconnectPolicy right) => left.Equals(right);

    public static bool operator !=(ReconnectPolicy left , ReconnectPolicy right) => !left.Equals(right);
  }
}