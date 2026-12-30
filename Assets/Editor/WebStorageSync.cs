using System.IO;
using UnityEditor;
using UnityEditor.Callbacks;
using UnityEngine;

namespace Bai25.Editor
{
    internal static class WebStorageSync
    {
        // Keep Unity's stock template and opt in before createUnityInstance runs.
        [PostProcessBuild(100)]
        private static void EnableWebStorageSync(BuildTarget target, string outputPath)
        {
            if (target != BuildTarget.WebGL || PlayerSettings.WebGL.template != "APPLICATION:Default") return;

            string path = Path.Combine(outputPath, "index.html");
            string html = File.ReadAllText(path);
            const string setting = "config.autoSyncPersistentDataPath = true;";
            const string placeholder = "// " + setting;
            if (html.Contains(placeholder))
                File.WriteAllText(path, html.Replace(placeholder, setting));
            else if (!html.Contains(setting))
                Debug.LogWarning("[WebStorageSync] Check the WebGL template for autoSyncPersistentDataPath.");
        }
    }
}
