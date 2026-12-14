using System.Collections.Generic;
using RGBPixelCanvas.Input;
using RGBPixelCanvas.Painting;
using UnityEngine;
using UnityEngine.EventSystems;

namespace RGBPixelCanvas.UI
{
    public sealed class EyedropperCursor : MonoBehaviour
    {
        [SerializeField] private CanvasNavigationInput input;
        [SerializeField] private CanvasPointerInput surface;
        [SerializeField] private CanvasNavigationController navigation;
        [SerializeField] private Texture2D cursorTexture;
        [SerializeField] private Vector2 hotspot = new Vector2(4, 27);
        private readonly List<RaycastResult> hits = new List<RaycastResult>(16);
        private PointerEventData pointer;
        private EventSystem eventSystem;
        private EyedropperTool tool;
        private BrushPaletteView palette;
        private MixedPalette colors;
        private Texture2D brush, currentCursor;
        private Color tip;
        public bool IsShowing => currentCursor && currentCursor == cursorTexture;
        public bool IsBrushShowing => currentCursor && currentCursor == brush;
        public void Initialize(EyedropperTool value, BrushPaletteView view, MixedPalette mixed)
        {
            if (tool != null) tool.Changed -= Refresh;
            palette = view; colors = mixed;
            tool = value;
            if (tool != null) tool.Changed += Refresh;
            SetVisible(false);
        }
        private void LateUpdate() => Refresh();
        private void Refresh()
        {
            bool available = isActiveAndEnabled && input && input.HasPointer && !input.IsSuspended && !input.PreviewHeld;
            UpdatePointer(input ? input.Position : Vector2.zero, available);
        }
        // Also usable by future pointer adapters without reading a particular mouse device.
        public void UpdatePointer(Vector2 position, bool available)
        {
            bool show = available && isActiveAndEnabled && tool != null && (tool.IsPicking || palette) &&
                surface && surface.isActiveAndEnabled && !surface.IsBlocked && navigation && !navigation.IsPanning &&
                navigation.TryLocalPoint(position, out _) &&
                RectTransformUtility.RectangleContainsScreenPoint((RectTransform)surface.transform, position);
            if (show)
            {
                var current = EventSystem.current;
                if (!current) show = false;
                else
                {
                    if (eventSystem != current) { eventSystem = current; pointer = new PointerEventData(current); }
                    pointer.Reset(); pointer.position = position; hits.Clear(); current.RaycastAll(pointer, hits);
                    show = hits.Count > 0 && hits[0].gameObject == surface.gameObject;
                }
            }
            SetVisible(show);
        }
        private void SetVisible(bool show)
        {
            Texture2D next = null;
            Vector2 point = Vector2.zero;
            if (show && tool.IsPicking)
            {
                next = cursorTexture;
                point = hotspot;
            }
            else if (show)
            {
                var c = colors.Active;
                Color selected = colors.Enabled ? new Color(c.R / 100f, c.G / 100f, c.B / 100f) : palette.ChannelColor;
                if (!brush || selected != tip)
                {
                    if (brush) Destroy(brush);
                    tip = selected;
                    brush = MakeBrush(tip);
                }
                next = brush;
                point = new Vector2(3, 28);
            }
            if (currentCursor == next) return;
            Cursor.SetCursor(next, point, CursorMode.Auto);
            currentCursor = next;
        }

        // Two screen pixels per cell. The white rim keeps black paint visible.
        private static readonly string[] Shape =
        {
            "            ### ",
            "           #hhw#",
            "          #hhww#",
            "         #hhww# ",
            "        #hhww#  ",
            "       #hhww#   ",
            "      ##hww#    ",
            "     #+s#w#     ",
            "    #++ss#      ",
            "   +##ss#       ",
            "  +ttt##        ",
            "  +tttt+        ",
            " +ttttt+        ",
            " +tttt+         ",
            "+ttt++          ",
            "++++            "
        };

        private static Texture2D MakeBrush(Color paint)
        {
            var texture = new Texture2D(32, 32, TextureFormat.RGBA32, false)
            { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < 32; y++)
            for (int x = 0; x < 32; x++)
            {
                Color color = Shape[y / 2][x / 2] switch
                {
                    '#' => new Color32(32, 26, 35, 255),
                    'h' => new Color32(255, 201, 117, 255),
                    'w' => new Color32(174, 87, 45, 255),
                    's' => new Color32(139, 158, 177, 255),
                    '+' => Color.white,
                    't' => paint,
                    _ => Color.clear
                };
                texture.SetPixel(x, 31 - y, color);
            }
            texture.Apply();
            return texture;
        }
        private void OnDisable() => SetVisible(false);
        private void OnApplicationFocus(bool focused) { if (!focused) SetVisible(false); }
        private void OnApplicationPause(bool paused) { if (paused) SetVisible(false); }
        private void OnDestroy()
        {
            if (tool != null) tool.Changed -= Refresh;
            SetVisible(false);
            if (brush) Destroy(brush);
        }
    }
}
