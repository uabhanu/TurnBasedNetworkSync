namespace Architecture.Core.Simulation
{
  using Contracts;
  using Events;
  using System;
  using UnityEngine;

  [DefaultExecutionOrder(SimulationConstants.PipelineExecutionOrder)]
  public sealed class LocalExecutionPipeline : MonoBehaviour , ILocalExecutionPipeline
  {
    private const int ZeroCount = 0;

    private readonly int _maxCommandsPerTick = SimulationConstants.DefaultMaxCommandsPerTick;

    private CommandProcessor _processor;

    [Header("Simulation Settings")]
    [SerializeField] private bool autoStepOnUpdate;

    [Header("SOAP Event Channels")]
    [SerializeField] private ScriptableEventICommand commandSubmittedEvent;
    [SerializeField] private ScriptableEventUint tickDispatchedEvent;

    public bool IsProcessing{get; private set;}
    public uint CurrentTick{get; private set;}
    public ScriptableEventICommand CommandSubmittedEvent{get => commandSubmittedEvent; set => commandSubmittedEvent = value;}
    public ScriptableEventUint TickDispatchedEvent{get => tickDispatchedEvent; set => tickDispatchedEvent = value;}

    private void Update()
    {
      if(autoStepOnUpdate && _processor != null && _processor.QueuedCount > ZeroCount) { StepSimulation(); }
    }

    /// <summary>
    ///   Initialises the pipeline with the required game state context.
    ///   Can be called on Awake or injected during setup.
    /// </summary>
    public void Initialize(IGameStateContext context) { _processor = new CommandProcessor(context); }

    public void EnqueueCommand(ICommand command)
    {
      _processor.Enqueue(command);

      if(commandSubmittedEvent != null) { commandSubmittedEvent.Raise(command); }
    }

    public void StepSimulation()
    {
      IsProcessing = true;
      int processedCount = ZeroCount;

      try
      {
        while(_processor.QueuedCount > ZeroCount && processedCount < _maxCommandsPerTick)
        {
          bool executed = _processor.ProcessNext();
          if(executed) { processedCount++; }
        }

        CurrentTick++;

        if(tickDispatchedEvent != null) { tickDispatchedEvent.Raise(CurrentTick); }
      }
      catch(Exception ex) { Debug.LogError($"[LocalExecutionPipeline] Error stepping simulation tick {CurrentTick}: {ex.Message}\n{ex.StackTrace}"); }
      finally { IsProcessing = false; }
    }

    public void ClearBuffer() { _processor?.Clear(); }
  }
}