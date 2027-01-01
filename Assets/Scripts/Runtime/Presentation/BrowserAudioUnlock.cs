namespace Runtime.Presentation
{
  using System;

  #if UNITY_WEBGL && !UNITY_EDITOR
    using System.Runtime.InteropServices;
  #endif

  using UnityEngine;

  public static class BrowserAudioUnlock
  {
    private static bool _isInstalled;

    public static bool IsInstalled => _isInstalled;

    #if UNITY_WEBGL && !UNITY_EDITOR
        [DllImport("__Internal")]
        private static extern void Proximity_InstallBrowserAudioUnlock();
    #endif

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    public static void Install()
    {
      if(_isInstalled) { return; }

      _isInstalled = true;

      #if UNITY_WEBGL && !UNITY_EDITOR
            Proximity_InstallBrowserAudioUnlock();
      #endif
    }

    public static void InstallWithCustomHandler(Action customInstaller)
    {
      if(_isInstalled) { return; }

      _isInstalled = true;
      customInstaller?.Invoke();
    }

    public static void ResetForTests() => _isInstalled = false;
  }
}