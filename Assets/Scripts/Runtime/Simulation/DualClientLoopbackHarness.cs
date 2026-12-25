namespace Runtime.Simulation
{
  using Architecture.Contracts;
  using Architecture.Core.Simulation;
  using System;
  using UnityEngine;

  [AddComponentMenu("TurnBasedSync/Simulation/Dual Client Loopback Harness")]
  public sealed class DualClientLoopbackHarness : MonoBehaviour
  {
    private const int DefaultBufferCapacity = 64;
    private const int MinimumBufferCapacity = 1;
    private const int ZeroCount = 0;
    private const long DefaultClientToHostMs = 40L;
    private const long DefaultHostToClientMs = 40L;
    private const long MillisecondsPerSecond = 1000L;
    private const long ZeroMs = 0L;
    
    private NetworkLatencySimulatorWrapper _outboundSimulator;
    private NetworkLatencySimulatorWrapper _inboundSimulator;
    private long _simulatedClockMs;

    [Header("Scene Wiring")]
    [SerializeField] private LocalExecutionPipeline targetPipeline;

    [Header("Loopback Parameters")]
    [SerializeField] private int bufferCapacity = DefaultBufferCapacity;
    [SerializeField] private long clientToHostLatencyMs = DefaultClientToHostMs;
    [SerializeField] private long hostToClientLatencyMs = DefaultHostToClientMs;
    [SerializeField] private long clientToHostDropIntervalMs;
    [SerializeField] private long hostToClientDropIntervalMs;

    [Header("Debug / Sandbox Preset")]
    [SerializeField] private PresetKind activePreset = PresetKind.Zero;
    [SerializeField] private bool applyPresetOnAwake;

    public int OutboundQueuedCount => _outboundSimulator?.QueuedCount ?? ZeroCount;
    public int InboundQueuedCount => _inboundSimulator?.QueuedCount ?? ZeroCount;
    public long SimulatedRttMs => clientToHostLatencyMs + hostToClientLatencyMs;

    private void Awake()
    {
      if(applyPresetOnAwake) { ApplyPresetKind(activePreset); }
      else { RebuildSimulators(); }
    }

    private void OnValidate()
    {
      if(bufferCapacity < MinimumBufferCapacity) { bufferCapacity = MinimumBufferCapacity; }

      if(clientToHostLatencyMs < ZeroMs) { clientToHostLatencyMs = ZeroMs; }

      if(hostToClientLatencyMs < ZeroMs) { hostToClientLatencyMs = ZeroMs; }

      if(clientToHostDropIntervalMs < ZeroMs) { clientToHostDropIntervalMs = ZeroMs; }

      if(hostToClientDropIntervalMs < ZeroMs) { hostToClientDropIntervalMs = ZeroMs; }
    }

    private void Update()
    {
      _simulatedClockMs += (long)(Time.deltaTime * MillisecondsPerSecond);
      PumpSimulators();
    }

    private void OnDestroy() { ResetLoopback(); }

    public void ApplyPresetKind(PresetKind kind)
    {
      activePreset = kind;

      LoopbackLatencyPreset preset = kind switch
      {
        PresetKind.Lan => LoopbackLatencyPreset.Lan ,
        PresetKind.MobileJitter => LoopbackLatencyPreset.MobileJitter ,
        PresetKind.Stress => LoopbackLatencyPreset.Stress ,
        _ => LoopbackLatencyPreset.Zero
      };

      ApplyPreset(preset);
    }

    public void ApplyPreset(LoopbackLatencyPreset preset)
    {
      clientToHostLatencyMs = preset.ClientToHostMs;
      hostToClientLatencyMs = preset.HostToClientMs;
      clientToHostDropIntervalMs = preset.DropIntervalMs;
      hostToClientDropIntervalMs = preset.DropIntervalMs;
      RebuildSimulators();
    }

    public bool SubmitClientCommand(ICommand command)
    {
      if(command == null) { throw new ArgumentNullException(nameof(command)); }

      return _outboundSimulator != null && _outboundSimulator.EnqueuePacket(command , _simulatedClockMs);
    }

    public void ResetLoopback()
    {
      _simulatedClockMs = ZeroMs;
      _outboundSimulator?.Clear();
      _inboundSimulator?.Clear();
    }

    private void RebuildSimulators()
    {
      _outboundSimulator = new(bufferCapacity , clientToHostLatencyMs , clientToHostDropIntervalMs);
      _inboundSimulator = new(bufferCapacity , hostToClientLatencyMs , hostToClientDropIntervalMs);
    }

    private void PumpSimulators()
    {
      if(_outboundSimulator != null && _inboundSimulator != null)
      {
        while(_outboundSimulator.TryDequeueReadyPacket(_simulatedClockMs , out ICommand toHost)) { _inboundSimulator.EnqueuePacket(toHost , _simulatedClockMs); }

        while(_inboundSimulator.TryDequeueReadyPacket(_simulatedClockMs , out ICommand toClientPipeline)) { targetPipeline?.EnqueueCommand(toClientPipeline); }
      }
    }
  }
}