namespace Runtime.Presentation
{
  using State;
  using System;

  public sealed class ProximityBoardPresenter : IDisposable
  {
    private readonly ScriptableEventProximityGameState _stateUpdatedEvent;
    private readonly IProximityBoardView _view;

    private bool _isEnabled;

    public ProximityBoardPresenter(IProximityBoardView view , ScriptableEventProximityGameState stateUpdatedEvent)
    {
      _view = view;
      _stateUpdatedEvent = stateUpdatedEvent;
    }

    public void Enable()
    {
      if(_isEnabled || _stateUpdatedEvent == null) { return; }

      _stateUpdatedEvent.OnRaised += HandleStateUpdated;
      _isEnabled = true;
    }

    public void Dispose()
    {
      if(!_isEnabled || _stateUpdatedEvent == null) { return; }

      _stateUpdatedEvent.OnRaised -= HandleStateUpdated;
      _isEnabled = false;
    }

    private void HandleStateUpdated(ProximityGameState state) { _view?.RenderState(in state); }
  }
}