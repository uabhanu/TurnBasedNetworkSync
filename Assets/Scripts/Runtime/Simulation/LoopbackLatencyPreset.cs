namespace Runtime.Simulation
{
  using System;

  [Serializable]
  public readonly struct LoopbackLatencyPreset
  {
    public readonly long ClientToHostMs;
    public readonly long HostToClientMs;
    public readonly long DropIntervalMs;

    public LoopbackLatencyPreset(long clientToHostMs , long hostToClientMs , long dropIntervalMs)
    {
      ClientToHostMs = clientToHostMs;
      HostToClientMs = hostToClientMs;
      DropIntervalMs = dropIntervalMs;
    }

    public static LoopbackLatencyPreset Zero => new(0L , 0L , 0L);
    public static LoopbackLatencyPreset Lan => new(15L , 15L , 0L);
    public static LoopbackLatencyPreset MobileJitter => new(85L , 95L , 5000L);
    public static LoopbackLatencyPreset Stress => new(180L , 180L , 2000L);
  }
}