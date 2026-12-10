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
        public bool IsShowing { get; private set; }
        public void Initialize(EyedropperTool value)
        {
            if (tool != null) tool.Changed -= Refresh;
            tool = value;
            if (tool != null) tool.Changed += Refresh;
            SetVisible(false);
        }
        private void LateUpdate() => Refresh();
        private void Refresh()
        {
            bool available = isActiveAndEnabled && input && input.HasPointer && !input.PreviewHeld;
            UpdatePointer(input ? input.Position : Vector2.zero, available);
        }
        // Also usable by future pointer adapters without reading a particular mouse device.
        public void UpdatePointer(Vector2 position, bool available)
        {
            bool show = available && isActiveAndEnabled && cursorTexture && tool != null && tool.IsPicking &&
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
            if (IsShowing == show) return;
            Cursor.SetCursor(show ? cursorTexture : null, show ? hotspot : Vector2.zero, CursorMode.Auto);
            IsShowing = show;
        }
        private void OnDisable() => SetVisible(false);
        private void OnApplicationFocus(bool focused) { if (!focused) SetVisible(false); }
        private void OnApplicationPause(bool paused) { if (paused) SetVisible(false); }
        private void OnDestroy() { if (tool != null) tool.Changed -= Refresh; SetVisible(false); }
    }
}
