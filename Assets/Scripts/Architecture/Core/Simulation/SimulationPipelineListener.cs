namespace Architecture.Core.Simulation
{
  using Contracts;
  using Events;
  using UnityEngine;
  using UnityEngine.Events;
  
  [AddComponentMenu("TurnBasedSync/Architecture/Simulation Pipeline Listener")]
  public sealed class SimulationPipelineListener : MonoBehaviour , ISimulationPipelineListener
  {
    [Header("SOAP Event Channels")]
    [SerializeField] private ScriptableEventICommand commandSubmittedEvent;
    [SerializeField] private ScriptableEventUint tickDispatchedEvent;

    [Header("Unity Event Callbacks")]
    [SerializeField] private UnityEvent<ICommand> onCommandSubmitted;
    [SerializeField] private UnityEvent<uint> onTickDispatched;

    public bool IsListening => enabled && (commandSubmittedEvent || tickDispatchedEvent);

    public ScriptableEventICommand CommandSubmittedEvent
    {
      get => commandSubmittedEvent;
      set
      {
        if(enabled && commandSubmittedEvent) { UnsubscribeCommandSubmitted(); }

        commandSubmittedEvent = value;

        if(enabled && commandSubmittedEvent) { SubscribeCommandSubmitted(); }
      }
    }

    public ScriptableEventUint TickDispatchedEvent
    {
      get => tickDispatchedEvent;
      set
      {
        if(enabled && tickDispatchedEvent) { UnsubscribeTickDispatched(); }

        tickDispatchedEvent = value;

        if(enabled && tickDispatchedEvent) { SubscribeTickDispatched(); }
      }
    }

    private void OnEnable()
    {
      SubscribeCommandSubmitted();
      SubscribeTickDispatched();
    }

    private void OnDisable()
    {
      UnsubscribeCommandSubmitted();
      UnsubscribeTickDispatched();
    }

    public void HandleCommandSubmitted(ICommand command) { onCommandSubmitted?.Invoke(command); }

    public void HandleTickDispatched(uint tick) { onTickDispatched?.Invoke(tick); }

    private void SubscribeCommandSubmitted()
    {
      if(!commandSubmittedEvent) { return; }

      commandSubmittedEvent.OnRaised += HandleCommandSubmitted;
    }

    private void UnsubscribeCommandSubmitted()
    {
      if(!commandSubmittedEvent) { return; }

      commandSubmittedEvent.OnRaised -= HandleCommandSubmitted;
    }

    private void SubscribeTickDispatched()
    {
      if(!tickDispatchedEvent) { return; }

      tickDispatchedEvent.OnRaised += HandleTickDispatched;
    }

    private void UnsubscribeTickDispatched()
    {
      if(!tickDispatchedEvent) { return; }

      tickDispatchedEvent.OnRaised -= HandleTickDispatched;
    }
  }
}