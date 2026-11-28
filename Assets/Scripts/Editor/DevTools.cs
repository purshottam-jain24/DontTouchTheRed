using System.IO;
using UnityEditor;
using UnityEngine;

namespace DTTR.EditorTools
{
    /// <summary>Editor-only helpers for testing.</summary>
    public static class DevTools
    {
        const string MenuRoot = "Tools/Don't Touch the Red/";

        [MenuItem(MenuRoot + "Reset Saved Progress")]
        static void ResetSave()
        {
            if (EditorApplication.isPlaying)
            {
                EditorUtility.DisplayDialog("Reset Saved Progress", "Stop Play mode first.", "OK");
                return;
            }
            if (!EditorUtility.DisplayDialog("Reset Saved Progress",
                    "Delete the editor's save file (best score, stats, settings, How to Play flag)?", "Delete", "Cancel"))
                return;

            string path = Path.Combine(Application.persistentDataPath, "save.json");
            foreach (string p in new[] { path, path + ".bak", path + ".tmp" })
                if (File.Exists(p)) File.Delete(p);
            Debug.Log("[Dev] Saved progress reset.");
        }

        [MenuItem(MenuRoot + "Set Best Score to 300 (unlock themes)")]
        static void SetBest300()
        {
            if (EditorApplication.isPlaying)
            {
                EditorUtility.DisplayDialog("Set Best Score", "Stop Play mode first.", "OK");
                return;
            }
            var store = new DTTR.Data.SaveStore();
            store.Load();
            if (store.Data.bestScore < 300) store.Data.bestScore = 300;
            store.Save();
            Debug.Log("[Dev] Best score set to " + store.Data.bestScore + ". All themes are unlocked.");
        }

        [MenuItem(MenuRoot + "Show Save File")]
        static void ShowSave() => EditorUtility.RevealInFinder(Application.persistentDataPath);
    }
}
