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
            const string enabled = "config.autoSyncPersistentDataPath = true;";
            const string disabled = "// " + enabled;
            var html = File.ReadAllText(path);
            if (html.Contains(disabled))
                File.WriteAllText(path, html.Replace(disabled, enabled));
            else if (!html.Contains(enabled))
                throw new BuildFailedException("Web index.html is missing the persistent data synchronization setting.");
        }
    }
}
