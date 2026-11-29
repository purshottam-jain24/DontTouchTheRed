using System.IO;
using UnityEditor.Android;
using UnityEngine;

namespace DTTR.EditorTools
{
    /// <summary>
    /// Unity generates the adaptive launcher icon but has no monochrome layer (Android 13+
    /// "themed icons"). After Unity writes the Gradle project, this copies the monochrome
    /// images from AndroidIcons/ into the launcher module and adds the layer to the icon XML.
    /// </summary>
    public sealed class AndroidIconPostprocess : IPostGenerateGradleAndroidProject
    {
        const string Drawable = "app_icon_monochrome";

        public int callbackOrder => 100;

        public void OnPostGenerateGradleAndroidProject(string unityLibraryPath)
        {
            string src = Path.GetFullPath("AndroidIcons");
            string res = Path.Combine(Path.GetDirectoryName(unityLibraryPath), "launcher", "src", "main", "res");
            if (!Directory.Exists(src) || !Directory.Exists(res))
            {
                Debug.LogWarning("[Icons] Monochrome icon skipped (missing " + (Directory.Exists(src) ? res : src) + ")");
                return;
            }

            foreach (string dir in Directory.GetDirectories(src))
            {
                string dst = Path.Combine(res, Path.GetFileName(dir));
                Directory.CreateDirectory(dst);
                File.Copy(Path.Combine(dir, Drawable + ".png"), Path.Combine(dst, Drawable + ".png"), true);
            }

            int patched = 0;
            foreach (string xml in Directory.GetFiles(res, "*.xml", SearchOption.AllDirectories))
            {
                string text = File.ReadAllText(xml);
                if (!text.Contains("<adaptive-icon") || text.Contains("<monochrome")) continue;
                text = text.Replace("</adaptive-icon>",
                    "    <monochrome android:drawable=\"@mipmap/" + Drawable + "\"/>\n</adaptive-icon>");
                File.WriteAllText(xml, text);
                patched++;
            }
            Debug.Log("[Icons] Added the monochrome layer to " + patched + " adaptive icon file(s)");
        }
    }
}
