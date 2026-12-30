mergeInto(LibraryManager.library, {
  ProximityLifecycle_Register: function () {
    if (typeof window === "undefined" || typeof document === "undefined") {
      return;
    }

    if (window.__proximityLifecycleRegistered) {
      return;
    }

    window.__proximityLifecycleRegistered = true;
    window.__proximityLifecycleHidden = document.hidden ? 1 : 0;
    window.__proximityLifecycleResumePending = 0;

    document.addEventListener("visibilitychange", function () {
      var nowHidden = document.hidden ? 1 : 0;
      if (window.__proximityLifecycleHidden === 1 && nowHidden === 0) {
        window.__proximityLifecycleResumePending = 1;
      }
      window.__proximityLifecycleHidden = nowHidden;
    });

    window.addEventListener("pagehide", function () {
      window.__proximityLifecycleHidden = 1;
    });

    window.addEventListener("pageshow", function () {
      window.__proximityLifecycleHidden = 0;
      window.__proximityLifecycleResumePending = 1;
    });

    window.addEventListener("online", function () {
      window.__proximityLifecycleResumePending = 1;
    });
  },

  ProximityLifecycle_IsHidden: function () {
    if (typeof window === "undefined" || typeof document === "undefined") {
      return 0;
    }

    return window.__proximityLifecycleHidden || (document.hidden ? 1 : 0);
  },

  ProximityLifecycle_ConsumeResumeFlag: function () {
    if (typeof window === "undefined") {
      return 0;
    }

    var pending = window.__proximityLifecycleResumePending ? 1 : 0;
    window.__proximityLifecycleResumePending = 0;
    return pending;
  }
});