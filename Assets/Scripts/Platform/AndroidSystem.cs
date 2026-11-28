using UnityEngine;

namespace DTTR.Platform
{
    /// <summary>Small Android integrations: the share sheet and sending the app to the background.</summary>
    public static class AndroidSystem
    {
        /// <summary>Opens the system share sheet with plain text. Needs no permissions.</summary>
        public static void ShareText(string text, string chooserTitle)
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                using (var intentClass = new AndroidJavaClass("android.content.Intent"))
                using (var intent = new AndroidJavaObject("android.content.Intent"))
                {
                    intent.Call<AndroidJavaObject>("setAction", intentClass.GetStatic<string>("ACTION_SEND")).Dispose();
                    intent.Call<AndroidJavaObject>("setType", "text/plain").Dispose();
                    intent.Call<AndroidJavaObject>("putExtra", intentClass.GetStatic<string>("EXTRA_TEXT"), text).Dispose();
                    using (var chooser = intentClass.CallStatic<AndroidJavaObject>("createChooser", intent, chooserTitle))
                    {
                        // currentActivity is shared and owned by Unity: don't dispose it.
                        UnityEngine.Android.AndroidApplication.currentActivity.Call("startActivity", chooser);
                    }
                }
            }
            catch (System.Exception e)
            {
                Debug.LogWarning("Share failed: " + e.Message);
            }
#else
            GUIUtility.systemCopyBuffer = text;
            Debug.Log("[Share] (editor) Copied to clipboard: " + text);
#endif
        }

        /// <summary>Back on the Home screen: leave the app the way Android apps normally do.</summary>
        public static void MoveToBackground()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                UnityEngine.Android.AndroidApplication.currentActivity.Call<bool>("moveTaskToBack", true);
            }
            catch (System.Exception)
            {
                Application.Quit();
            }
#else
            Debug.Log("[Back] On Home: the app would move to the background on Android.");
#endif
        }
    }
}
