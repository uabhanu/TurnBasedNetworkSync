namespace Runtime.Lobby
{
  using UnityEngine;

  public sealed class SessionLifecycleObserver : MonoBehaviour
  {
    private MatchReconnectController _controller;
    private bool _lastBrowserHidden;
    private bool _pausedByApplication;

    public void Bind(MatchReconnectController controller)
    {
      _controller = controller;
      _lastBrowserHidden = WebGlLifecycleBridge.IsDocumentHidden();
    }

    public void Unbind() => _controller = null;

    private void OnEnable()
    {
      WebGlLifecycleBridge.Register();
      _lastBrowserHidden = WebGlLifecycleBridge.IsDocumentHidden();
    }

    private void OnApplicationPause(bool pauseStatus)
    {
      _pausedByApplication = pauseStatus;
      _controller?.NotifyApplicationPaused(pauseStatus);
    }

    private void OnApplicationFocus(bool hasFocus)
    {
      if(_pausedByApplication || Application.runInBackground) { return; }

      if(!hasFocus) { _controller?.NotifyApplicationPaused(true); }
      else { _controller?.NotifyApplicationPaused(false); }
    }

    private void Update()
    {
      if(_controller == null) { return; }

      bool currentlyHidden = WebGlLifecycleBridge.IsDocumentHidden();
      if(currentlyHidden != _lastBrowserHidden)
      {
        _lastBrowserHidden = currentlyHidden;
        _controller.NotifyBrowserVisibilityChanged(currentlyHidden);
      }
      else if(WebGlLifecycleBridge.ConsumeResumeFlag()) { _controller.NotifyBrowserVisibilityChanged(false); }

      _controller.Tick(Time.unscaledDeltaTime);
    }
  }
}