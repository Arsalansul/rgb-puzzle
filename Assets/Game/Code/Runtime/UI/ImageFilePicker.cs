using System;
using System.Runtime.InteropServices;

namespace RGBPixelCanvas.UI
{
    public interface IImageFilePicker { string Pick(); }
    // Platform boundary: image conversion and game state never depend on the OS dialog.
    public sealed class ImageFilePicker : IImageFilePicker
    {
        public string Pick()
        {
#if UNITY_EDITOR
            return UnityEditor.EditorUtility.OpenFilePanelWithFilters("PNG / JPEG", "", new[] { "Images", "png,jpg,jpeg" });
#elif UNITY_STANDALONE_WIN
            IntPtr buffer = Marshal.AllocHGlobal(32768 * 2);
            try
            {
                Marshal.WriteInt16(buffer, 0);
                var dialog = new OpenFileName { size = Marshal.SizeOf<OpenFileName>(), owner = GetActiveWindow(), file = buffer, maxFile = 32768,
                    filter = "PNG / JPEG\0*.png;*.jpg;*.jpeg\0\0", flags = 0x00001000 | 0x00000800 | 0x00080000 | 0x00000008 };
                if (GetOpenFileName(dialog)) return Marshal.PtrToStringUni(buffer);
                if (CommDlgExtendedError() != 0) throw new System.IO.IOException("Image picker failed");
                return null;
            }
            finally { Marshal.FreeHGlobal(buffer); }
#else
            throw new PlatformNotSupportedException("Image file selection is not supported on this platform");
#endif
        }
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        private sealed class OpenFileName
        {
            public int size; public IntPtr owner, instance; public string filter;
            public IntPtr customFilter; public int maxCustomFilter, filterIndex;
            public IntPtr file; public int maxFile; public IntPtr fileTitle; public int maxFileTitle;
            public string initialDirectory, title; public int flags; public short fileOffset, extensionOffset;
            public string defaultExtension; public IntPtr customData, hook; public string templateName;
            public IntPtr reserved; public int reserved2, flagsEx;
        }
        [DllImport("comdlg32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)] private static extern bool GetOpenFileName([In, Out] OpenFileName data);
        [DllImport("comdlg32.dll")] private static extern int CommDlgExtendedError();
        [DllImport("user32.dll")] private static extern IntPtr GetActiveWindow();
#endif
    }
}
