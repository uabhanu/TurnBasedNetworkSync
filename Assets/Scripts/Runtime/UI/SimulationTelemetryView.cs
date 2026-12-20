namespace Runtime.UI
{
  using Architecture.Contracts;
  using Architecture.Events;
  using UnityEngine;

  [AddComponentMenu("TurnBasedSync/UI/Simulation Telemetry View")]
  public sealed class SimulationTelemetryView : MonoBehaviour , ISimulationTelemetryView
  {
    private SimulationTelemetryPresenter _presenter;

    [Header("SOAP Event Channels")]
    [SerializeField] private ScriptableEventICommand commandSubmittedEvent;
    [SerializeField] private ScriptableEventUint tickDispatchedEvent;

    public ScriptableEventICommand CommandSubmittedEvent{get => commandSubmittedEvent; set => commandSubmittedEvent = value;}
    public uint DisplayedTick{get; private set;}
    public ICommand LastReceivedCommand{get; private set;}
    public ScriptableEventUint TickDispatchedEvent{get => tickDispatchedEvent; set => tickDispatchedEvent = value;}

    private void Awake() { _presenter = new(this , tickDispatchedEvent , commandSubmittedEvent); }

    private void OnEnable() { _presenter?.Enable(); }

    private void OnDisable() { _presenter?.Disable(); }

    public void UpdateTickDisplay(uint tick) => DisplayedTick = tick;

    public void UpdateCommandDisplay(ICommand command) => LastReceivedCommand = command;
  }
}