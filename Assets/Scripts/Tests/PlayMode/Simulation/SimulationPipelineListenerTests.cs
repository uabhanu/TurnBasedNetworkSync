namespace Tests.PlayMode.Simulation
{
  using Architecture.Contracts;
  using Architecture.Core.Simulation;
  using Architecture.Events;
  using NUnit.Framework;
  using System;
  using UnityEngine;

  [TestFixture]
  public sealed class SimulationPipelineListenerTests
  {
    private const string TestListenerObjectName = "Test_Listener";
    private const uint TestTick = SimulationConstants.InitialTick + SimulationConstants.SingleTickStep;

    private GameObject _listenerObject;
    private SimulationPipelineListener _listener;
    private ScriptableEventICommand _commandSubmittedEvent;
    private ScriptableEventUint _tickDispatchedEvent;

    private sealed class MockTestCommand : ICommand
    {
      public CommandTypeId CommandTypeId{get;} = default;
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
      _commandSubmittedEvent = ScriptableObject.CreateInstance<ScriptableEventICommand>();
      _tickDispatchedEvent = ScriptableObject.CreateInstance<ScriptableEventUint>();
      _listenerObject = new GameObject(TestListenerObjectName);
      _listener = _listenerObject.AddComponent<SimulationPipelineListener>();
      _listener.CommandSubmittedEvent = _commandSubmittedEvent;
      _listener.TickDispatchedEvent = _tickDispatchedEvent;
    }

    [TearDown]
    public void TearDown()
    {
      if(_listenerObject != null) { UnityEngine.Object.DestroyImmediate(_listenerObject); }

      if(_commandSubmittedEvent != null) { UnityEngine.Object.DestroyImmediate(_commandSubmittedEvent); }

      if(_tickDispatchedEvent != null) { UnityEngine.Object.DestroyImmediate(_tickDispatchedEvent); }
    }

    [Test]
    public void TickDispatched_PropagatesToListener_WhenSubscribed()
    {
      uint receivedTick = SimulationConstants.InitialTick;
      Action<uint> handler = tick => receivedTick = tick;
      _tickDispatchedEvent.OnRaised += handler;

      try
      {
        Assert.That(_listener.IsListening , Is.True);
        _tickDispatchedEvent.Raise(TestTick);
        Assert.That(receivedTick , Is.EqualTo(TestTick));
      }
      finally { _tickDispatchedEvent.OnRaised -= handler; }
    }

    [Test]
    public void CommandSubmitted_PropagatesToListener_WhenSubscribed()
    {
      ICommand receivedCommand = null;
      Action<ICommand> handler = cmd => receivedCommand = cmd;
      _commandSubmittedEvent.OnRaised += handler;
      MockTestCommand command = new();

      try
      {
        Assert.That(_listener.IsListening , Is.True);
        _commandSubmittedEvent.Raise(command);
        Assert.That(receivedCommand , Is.SameAs(command));
      }
      finally { _commandSubmittedEvent.OnRaised -= handler; }
    }

    [Test]
    public void UnsubscribedListener_DoesNotReceiveChannelEvents()
    {
      _listener.enabled = false;

      Assert.That(_listener.IsListening , Is.False);
      Assert.DoesNotThrow(() => _tickDispatchedEvent.Raise(TestTick));
      Assert.DoesNotThrow(() => _commandSubmittedEvent.Raise(new MockTestCommand()));
    }
  }
}