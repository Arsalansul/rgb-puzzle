using System.IO;
using UnityEditor;
using UnityEditor.Callbacks;

internal static class WebPlayerLayout
{
    [PostProcessBuild(1000)]
    public static void Apply(BuildTarget target, string path)
    {
        if (target != BuildTarget.WebGL) return;
        var file = Path.Combine(path, "index.html");
        var html = File.ReadAllText(file);
        if (!html.Contains("unity-canvas") || html.Contains("unity-footer") ||
            html.Contains("rgb-player-layout")) return;

        File.WriteAllText(file, html.Replace("</body>", Layout + "</body>"));
    }

    private const string Layout = @"
<style id='rgb-player-layout'>
  html, body { margin: 0; width: 100%; height: 100%; overflow: hidden; background: #030b16; }
  #unity-canvas { display: block; width: 100% !important; height: 100% !important; }
</style>
<script>
(() => {
  const player = document.getElementById('unity-canvas');
  // itch.io controls fullscreen in the parent page. Its iframe receives resize.
  function restoreFocus() {
    if (document.hidden) return;
    if (document.activeElement !== document.body && document.activeElement !== player) return;
    window.focus();
    player.focus({ preventScroll: true });
  }
  let pending;
  function onResize() {
    requestAnimationFrame(restoreFocus);
    clearTimeout(pending);
    pending = setTimeout(restoreFocus, 180);
  }
  window.addEventListener('resize', onResize);
  document.addEventListener('fullscreenchange', onResize);
  document.addEventListener('webkitfullscreenchange', onResize);
})();
</script>
";
}
