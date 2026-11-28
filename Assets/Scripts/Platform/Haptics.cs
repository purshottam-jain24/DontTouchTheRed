using System;
using UnityEngine;

namespace DTTR.Platform
{
    /// <summary>
    /// Haptic feedback through Android's View.performHapticFeedback. This needs no VIBRATE
    /// permission and follows the phone's own touch-feedback setting. JNI handles are cached,
    /// so a tap costs no allocations.
    /// </summary>
    public sealed class Haptics : IDisposable
    {
        // android.view.HapticFeedbackConstants
        const int VirtualKey = 1;    // light tick, for tapping a safe circle
        const int LongPress = 0;     // stronger, for game over (all API levels)
        const int Reject = 17;       // strongest "error" pattern, API 30+

        public bool Enabled = true;

#if UNITY_ANDROID && !UNITY_EDITOR
        IntPtr _view = IntPtr.Zero;
        IntPtr _method;
        readonly jvalue[] _lightArgs = new jvalue[1];
        readonly jvalue[] _heavyArgs = new jvalue[1];
        readonly Action _light, _heavy;

        public Haptics()
        {
            try
            {
                // currentActivity is shared and owned by Unity, so it is not disposed here.
                var activity = UnityEngine.Android.AndroidApplication.currentActivity;
                using (var window = activity.Call<AndroidJavaObject>("getWindow"))
                using (var view = window.Call<AndroidJavaObject>("getDecorView"))
                using (var viewClass = new AndroidJavaClass("android.view.View"))
                {
                    _view = AndroidJNI.NewGlobalRef(view.GetRawObject());
                    _method = AndroidJNI.GetMethodID(viewClass.GetRawClass(), "performHapticFeedback", "(I)Z");
                }
                int sdk;
                using (var version = new AndroidJavaClass("android.os.Build$VERSION")) sdk = version.GetStatic<int>("SDK_INT");
                _lightArgs[0].i = VirtualKey;
                _heavyArgs[0].i = sdk >= 30 ? Reject : LongPress;
                _light = () => Perform(_lightArgs);
                _heavy = () => Perform(_heavyArgs);
            }
            catch (Exception e)
            {
                Debug.LogWarning("Haptics unavailable: " + e.Message);
                _view = IntPtr.Zero;
            }
        }

        void Perform(jvalue[] args)
        {
            if (_view != IntPtr.Zero) AndroidJNI.CallBooleanMethod(_view, _method, args);
        }

        public void Tap()
        {
            if (Enabled && _view != IntPtr.Zero) UnityEngine.Android.AndroidApplication.InvokeOnUIThread(_light);
        }

        public void GameOver()
        {
            if (Enabled && _view != IntPtr.Zero) UnityEngine.Android.AndroidApplication.InvokeOnUIThread(_heavy);
        }

        public void Dispose()
        {
            if (_view == IntPtr.Zero) return;
            AndroidJNI.DeleteGlobalRef(_view);
            _view = IntPtr.Zero;
        }
#else
        public void Tap() { }
        public void GameOver() { }
        public void Dispose() { }
#endif
    }
}
