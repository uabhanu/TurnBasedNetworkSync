namespace Tests.PlayMode.Simulation
{
  using Architecture.Contracts;
  using Architecture.Core.Simulation;
  using Architecture.Events;
  using NUnit.Framework;
  using Runtime.UI;
  using System;
  using UnityEngine;

  [TestFixture]
  public sealed class SimulationSoapBindingTests
  {
    private const string PipelineObjectName = "Pipeline_Test";

    private ScriptableEventICommand _commandEvent;
    private MockTelemetryView _mockView;
    private LocalExecutionPipeline _pipeline;
    private GameObject _pipelineObject;
    private SimulationTelemetryPresenter _presenter;
    private ScriptableEventUint _tickEvent;

    private sealed class MockTelemetryView : ISimulationTelemetryView
    {
      public uint DisplayedTick{get; private set;}
      public ICommand LastReceivedCommand{get; private set;}

      public void UpdateTickDisplay(uint tick) => DisplayedTick = tick;

      public void UpdateCommandDisplay(ICommand command) => LastReceivedCommand = command;
    }

    private sealed class MockTestCommand : ICommand
    {
      public CommandTypeId CommandTypeId{get;} = CommandTypeId.MockIncrement;
      public byte PlayerId{get;} = SimulationConstants.DefaultInitialPlayerId;
      public int SequenceTag{get;}
      public int TickId{get;} = (int)SimulationConstants.InitialTick;
      public long Timestamp{get;}

      public void Execute(IGameStateContext context) {}

      public byte[] Serialize() => Array.Empty<byte>();
    }

    [SetUp]
    public void SetUp()
    {
      _tickEvent = ScriptableObject.CreateInstance<ScriptableEventUint>();
      _commandEvent = ScriptableObject.CreateInstance<ScriptableEventICommand>();

      _pipelineObject = new(PipelineObjectName);
      _pipeline = _pipelineObject.AddComponent<LocalExecutionPipeline>();
      _pipeline.TickDispatchedEvent = _tickEvent;
      _pipeline.CommandSubmittedEvent = _commandEvent;
      _pipeline.Initialize(MockSimulationContextFactory.CreateEmptyContext());

      _mockView = new();
      _presenter = new(_mockView , _tickEvent , _commandEvent);
      _presenter.Enable();
    }

    [TearDown]
    public void TearDown()
    {
      _presenter?.Dispose();

      if(_pipelineObject != null) { UnityEngine.Object.DestroyImmediate(_pipelineObject); }

      if(_tickEvent != null) { UnityEngine.Object.DestroyImmediate(_tickEvent); }

      if(_commandEvent != null) { UnityEngine.Object.DestroyImmediate(_commandEvent); }
    }

    [Test]
    public void StepSimulation_RaisesSoapTickEvent_AndUpdatesView()
    {
      _pipeline.StepSimulation();

      Assert.That(_mockView.DisplayedTick , Is.EqualTo(SimulationConstants.InitialTick + SimulationConstants.SingleTickStep));
    }

    [Test]
    public void EnqueueCommand_RaisesSoapCommandEvent_AndUpdatesView()
    {
      MockTestCommand command = new();

      _pipeline.EnqueueCommand(command);

      Assert.That(_mockView.LastReceivedCommand , Is.SameAs(command));
    }
  }
}