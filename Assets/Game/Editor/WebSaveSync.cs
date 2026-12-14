using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;

namespace RGBPixelCanvas.Editor
{
    internal sealed class WebSaveSync : IPostprocessBuildWithReport
    {
        public int callbackOrder => 0;

        public void OnPostprocessBuild(BuildReport report)
        {
            if (report.summary.platform != BuildTarget.WebGL) return;

            var path = Path.Combine(report.summary.outputPath, "index.html");
            var html = File.ReadAllText(path);
            var updated = EnableSync(html);
            if (updated != html) File.WriteAllText(path, updated);
        }

        internal static string EnableSync(string html)
        {
            const string enabled = "config.autoSyncPersistentDataPath = true;";
            const string disabled = "// " + enabled;
            if (html.Contains(disabled)) return html.Replace(disabled, enabled);
            if (html.Contains(enabled)) return html;

            // Minimal passes the options inline instead of declaring a config variable.
            const string start = "createUnityInstance(document.querySelector(\"#unity-canvas\"), {";
            const string option = "autoSyncPersistentDataPath: true,";
            if (html.Contains(start))
            {
                if (html.Contains(option)) return html;
                if (!html.Contains("autoSyncPersistentDataPath"))
                    return html.Replace(start, start + "\n        " + option);
            }
            throw new BuildFailedException("Web index.html is missing the persistent data synchronization setting.");
        }
    }
}
