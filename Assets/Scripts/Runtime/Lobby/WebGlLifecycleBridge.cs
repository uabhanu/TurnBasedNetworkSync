namespace Runtime.Lobby
{
  #if UNITY_WEBGL && !UNITY_EDITOR
    using System.Runtime.InteropServices;
  #endif

  public static class WebGlLifecycleBridge
  {
    #if UNITY_WEBGL && !UNITY_EDITOR
        private const int NativeTrue = 1;
    #endif

    public static void Register()
    {
      #if UNITY_WEBGL && !UNITY_EDITOR
            ProximityLifecycle_Register();
      #endif
    }

    public static bool IsDocumentHidden()
    {
      #if UNITY_WEBGL && !UNITY_EDITOR
            return ProximityLifecycle_IsHidden() == NativeTrue;
      #else
        return false;
      #endif
    }

    public static bool ConsumeResumeFlag()
    {
      #if UNITY_WEBGL && !UNITY_EDITOR
            return ProximityLifecycle_ConsumeResumeFlag() == NativeTrue;
      #else
        return false;
      #endif
    }

      #if UNITY_WEBGL && !UNITY_EDITOR
          [DllImport("__Internal")]
          private static extern void ProximityLifecycle_Register();

          [DllImport("__Internal")]
          private static extern int ProximityLifecycle_IsHidden();

          [DllImport("__Internal")]
          private static extern int ProximityLifecycle_ConsumeResumeFlag();
      #endif
  }
}