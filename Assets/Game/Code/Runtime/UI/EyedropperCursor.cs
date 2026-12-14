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
        [SerializeField] private Texture2D cursorTexture, brushTexture;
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
            else if (show && brushTexture)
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
                point = new Vector2(1, 1);
            }
            if (currentCursor == next) return;
            Cursor.SetCursor(next, point, CursorMode.Auto);
            currentCursor = next;
        }

        private Texture2D MakeBrush(Color paint)
        {
            var pixels = brushTexture.GetPixels32();
            for (int i = 0; i < pixels.Length; i++)
            {
                Color source = pixels[i];
                // Cyan encodes paint intensity. Preserve neutral highlights and warm metal.
                float intensity = Mathf.Min(source.g, source.b) - source.r;
                if (intensity <= 0f || source.a == 0f) continue;
                Color tinted = Color.white * source.r + paint * intensity;
                tinted.a = source.a;
                pixels[i] = tinted;
            }
            var texture = new Texture2D(brushTexture.width, brushTexture.height, TextureFormat.RGBA32, false)
            { wrapMode = TextureWrapMode.Clamp };
            texture.SetPixels32(pixels);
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
