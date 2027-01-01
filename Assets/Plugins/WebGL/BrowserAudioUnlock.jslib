mergeInto(LibraryManager.library, {
  Proximity_InstallBrowserAudioUnlock: function () {
    if (typeof window === 'undefined' || window.__proximityAudioUnlockInstalled) {
      return;
    }

    window.__proximityAudioUnlockInstalled = true;

    var removeListeners = function () {
      window.removeEventListener('pointerdown', tryUnlockAudio, true);
      window.removeEventListener('touchend', tryUnlockAudio, true);
      window.removeEventListener('click', tryUnlockAudio, true);
      window.removeEventListener('keydown', tryUnlockAudio, true);
    };

    var tryUnlockAudio = function () {
      try {
        var audioContext = null;
        if (typeof WEBAudio !== 'undefined' && WEBAudio && WEBAudio.audioContext) {
          audioContext = WEBAudio.audioContext;
        } else if (typeof Module !== 'undefined' && Module && Module.WEBAudio && Module.WEBAudio.audioContext) {
          audioContext = Module.WEBAudio.audioContext;
        }

        if (!audioContext) {
          return;
        }

        if (audioContext.state === 'suspended' || audioContext.state === 'interrupted') {
          var resumePromise = audioContext.resume();
          if (resumePromise && typeof resumePromise.then === 'function') {
            resumePromise.then(function () {
              if (audioContext.state === 'running') {
                removeListeners();
              }
            }).catch(function () { });
          }
        }

        if (audioContext.state === 'running') {
          removeListeners();
        }
      } catch (_) {
        // Retry on the next user gesture if the browser defers unlock.
      }
    };

    window.addEventListener('pointerdown', tryUnlockAudio, true);
    window.addEventListener('touchend', tryUnlockAudio, true);
    window.addEventListener('click', tryUnlockAudio, true);
    window.addEventListener('keydown', tryUnlockAudio, true);
  }
});