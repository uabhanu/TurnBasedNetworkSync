namespace Runtime.Presentation
{
  using State;
  using System;

  public sealed class ProximityHudPresenter : IDisposable
  {
    private readonly IProximityHudView _view;
    private readonly ScriptableEventProximityGameState _stateUpdatedEvent;
    private readonly ScriptableEventNetworkDiagnosticsSnapshot _diagnosticsUpdatedEvent;
    private bool _isEnabled;

    public ProximityHudPresenter(IProximityHudView view , ScriptableEventProximityGameState stateUpdatedEvent , ScriptableEventNetworkDiagnosticsSnapshot diagnosticsUpdatedEvent)
    {
      _view = view;
      _stateUpdatedEvent = stateUpdatedEvent;
      _diagnosticsUpdatedEvent = diagnosticsUpdatedEvent;
    }

    public void Enable()
    {
      if(_isEnabled) { return; }

      if(_stateUpdatedEvent != null) { _stateUpdatedEvent.OnRaised += HandleStateUpdated; }

      if(_diagnosticsUpdatedEvent != null) { _diagnosticsUpdatedEvent.OnRaised += HandleDiagnosticsUpdated; }

      _isEnabled = true;
    }

    public void Dispose()
    {
      if(!_isEnabled) { return; }

      if(_stateUpdatedEvent != null) { _stateUpdatedEvent.OnRaised -= HandleStateUpdated; }

      if(_diagnosticsUpdatedEvent != null) { _diagnosticsUpdatedEvent.OnRaised -= HandleDiagnosticsUpdated; }

      _isEnabled = false;
    }

    private void HandleStateUpdated(ProximityGameState state) { _view?.RenderGameState(in state); }

    private void HandleDiagnosticsUpdated(NetworkDiagnosticsSnapshot diagnostics) { _view?.RenderDiagnostics(in diagnostics); }
  }
}