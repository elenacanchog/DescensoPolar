mergeInto(LibraryManager.library, {
    InitWebGLAudioUnlock: function () {
        if (window._unityAudioUnlockReady) return;
        window._unityAudioUnlockReady = true;

        var resumeUnityAudio = function () {
            try {
                if (typeof WEBAudio !== "undefined" && WEBAudio.audioContext) {
                    if (WEBAudio.audioContext.state !== "running") {
                        WEBAudio.audioContext.resume();
                    }
                }
            } catch (e) {}
        };

        var events = ["pointerdown", "mousedown", "touchstart", "keydown"];
        for (var i = 0; i < events.length; i++) {
            window.addEventListener(events[i], resumeUnityAudio, true);
            document.addEventListener(events[i], resumeUnityAudio, true);
        }
    }
});