using RGBPixelCanvas.Canvas;
using RGBPixelCanvas.Input;
using UnityEngine;

namespace RGBPixelCanvas.UI
{
    [DefaultExecutionOrder(-100)]
    public sealed class CanvasNavigationController : MonoBehaviour
    {
        [SerializeField] private CanvasNavigationInput input;
        [SerializeField] private CanvasPointerInput paintInput;
        [SerializeField] private RectTransform viewport, content;
        [SerializeField, Min(1)] private float maximumZoom = 64;
        [SerializeField, Min(.001f)] private float zoomSensitivity = .15f;
        private CanvasViewport state;
        private Vector2 previous;
        public bool IsPanning { get; private set; }
        public CanvasViewport State => state;
        public RectTransform Viewport => viewport;
        public RectTransform Content => content;
        public ICanvasNavigationInput Input => input;

        private void Awake() => state = new CanvasViewport(maximumZoom);
        private void Start()
        {
            var view = content.GetComponent<CanvasTextureView>();
            if (!view || !view.IsReady) return;
            UnityEngine.Canvas.ForceUpdateCanvases();
            float scale = Mathf.Min(viewport.rect.width / view.Width, viewport.rect.height / view.Height);
            var size = new Vector2(view.Width * scale, view.Height * scale);
            viewport.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, size.x);
            viewport.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, size.y);
            content.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, size.x);
            content.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, size.y);
            Apply();
        }
        private void Update() => ProcessInput(input);

        public void ProcessInput(ICanvasNavigationInput source)
        {
            if (!source.HasPointer) { CancelNavigation(); return; }
            bool inside = TryLocalPoint(source.Position, out var point);
            if (source.PanPressed && inside)
            {
                IsPanning = true;
                paintInput.SetNavigationBlocked(true);
                previous = point;
            }
            if (!source.PanHeld && IsPanning) CancelNavigation();
            if (IsPanning)
            {
                PanBy(point - previous);
                previous = point;
            }
            if (inside && source.ZoomDelta != 0)
                ZoomAt(point, Mathf.Exp(Mathf.Clamp(source.ZoomDelta * zoomSensitivity, -2, 2)));
            paintInput.UpdateScreenPosition(source.Position);
        }

        // Gesture adapters can use the same normalized navigation API as desktop actions.
        public void ZoomAt(Vector2 focus, float factor)
        {
            paintInput.CancelStroke();
            state.ZoomAt(factor, focus.x, focus.y);
            Apply();
        }
        public void PanBy(Vector2 delta)
        {
            paintInput.CancelStroke();
            state.PanBy(delta.x, delta.y);
            Apply();
        }
        public void FocusPixel(int x, int y, int width, int height)
        {
            if (width <= 0 || height <= 0 || x < 0 || y < 0 || x >= width || y >= height)
                throw new System.ArgumentOutOfRangeException(nameof(x));
            paintInput.CancelStroke();
            CancelNavigation();
            double zoom = Mathf.Max((float)state.Zoom, 24f / Mathf.Min(content.rect.width / width, content.rect.height / height));
            state.ZoomAt(zoom / state.Zoom, 0, 0);
            state.PanBy(-((x + .5) / width - .5) * state.Zoom - state.X,
                -((y + .5) / height - .5) * state.Zoom - state.Y);
            Apply();
        }
        public bool TryLocalPoint(Vector2 screen, out Vector2 normalized)
        {
            RectTransformUtility.ScreenPointToLocalPointInRectangle(viewport, screen, null, out var point);
            normalized = new Vector2(point.x / viewport.rect.width, point.y / viewport.rect.height);
            return viewport.rect.Contains(point);
        }
        private void Apply()
        {
            content.localScale = Vector3.one * (float)state.Zoom;
            content.anchoredPosition = new Vector2((float)state.X * viewport.rect.width, (float)state.Y * viewport.rect.height);
        }
        private void CancelNavigation()
        {
            IsPanning = false;
            if (paintInput) paintInput.SetNavigationBlocked(false);
        }
        private void OnDisable() => CancelNavigation();
        private void OnApplicationFocus(bool focused) { if (!focused) CancelNavigation(); }
        private void OnApplicationPause(bool paused) { if (paused) CancelNavigation(); }
    }
}
