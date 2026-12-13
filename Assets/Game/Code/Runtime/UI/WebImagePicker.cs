#if UNITY_WEBGL && !UNITY_EDITOR
using System;
using System.Runtime.InteropServices;
using RGBPixelCanvas.Painting;

namespace RGBPixelCanvas.UI
{
    internal static class WebImagePicker
    {
        private delegate void Result(int status);
        private const string TemporaryPath = "/tmp/rgb-pixel-canvas-import";
        private static readonly Result Callback = Complete;
        private static Action<string> pending;

        [DllImport("__Internal")]
        private static extern void RGBPickImage(string temporaryPath, int maximumBytes, Result callback);

        public static void Pick(Action<string> onResult)
        {
            if (pending != null) return;
            pending = onResult;
            RGBPickImage(TemporaryPath, LocalImageLoader.MaximumBytes, Callback);
        }

        [AOT.MonoPInvokeCallback(typeof(Result))]
        private static void Complete(int status)
        {
            var onResult = pending;
            pending = null;
            if (status != 0) onResult?.Invoke(status == 1 ? TemporaryPath : null);
        }
    }
}
#endif
