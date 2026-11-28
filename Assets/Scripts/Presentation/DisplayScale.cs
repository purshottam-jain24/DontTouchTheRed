using UnityEngine;

namespace DTTR.Presentation
{
    /// <summary>
    /// Converts Android dp to screen pixels. The UI canvas is scaled by <see cref="Density"/>,
    /// so one canvas unit is one dp everywhere in the game.
    /// </summary>
    public static class DisplayScale
    {
        // Smallest layout we design for, in dp. Very small or very dense screens are scaled to fit it.
        const float MinWidthDp = 320f;
        const float MinHeightDp = 560f;

        public static float Density()
        {
            float density = 0f;

#if UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                int dpi = UnityEngine.Android.AndroidApplication.currentConfiguration.densityDpi;
                if (dpi > 0) density = dpi / 160f;
            }
            catch (System.Exception e)
            {
                Debug.LogWarning("Could not read display density: " + e.Message);
            }
            if (density <= 0f && Screen.dpi > 0f) density = Screen.dpi / 160f;
#else
            // Editor and desktop: treat the window like a ~400 dp wide phone.
            density = Mathf.Min(Screen.width / 400f, Screen.height / 760f);
#endif

            if (density <= 0f) density = 1f;
            float fit = Mathf.Min(Screen.width / MinWidthDp, Screen.height / MinHeightDp);
            return Mathf.Max(0.5f, Mathf.Min(density, fit));
        }
    }
}
