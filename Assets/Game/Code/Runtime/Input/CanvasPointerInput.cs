using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace RGBPixelCanvas.Input
{
    [RequireComponent(typeof(RectTransform))]
    public sealed class CanvasPointerInput : MonoBehaviour, IPointerDownHandler, IPointerUpHandler,
        IDragHandler, IInitializePotentialDragHandler, IPointerExitHandler, IPointerEnterHandler
    {
        private RectTransform surface;
        [SerializeField] private RectTransform viewport;
        private bool navigationBlocked;
        private bool previewBlocked;
        private bool modalBlocked;
        public bool IsBlocked => navigationBlocked || previewBlocked || modalBlocked;
        public void SetModalBlocked(bool blocked)
        {
            modalBlocked = blocked;
            if (blocked) CancelStroke();
        }
        public void SetPreviewBlocked(bool blocked)
        {
            previewBlocked = blocked;
            if (blocked) CancelStroke();
        }
        private int pointerId = int.MinValue;
        private PointerEventData.InputButton activeButton;
        public int StrokeDirection { get; private set; } = 1;
        public event Action<Vector2> StrokeStarted;
        public event Action StrokeEnded;
        public Vector2 Position { get; private set; }
        public bool IsHeld => pointerId != int.MinValue;
        public bool IsInside { get; private set; }
        public int PathVersion { get; private set; }
        private void Awake() => surface = (RectTransform)transform;
        public void OnInitializePotentialDrag(PointerEventData data) => data.useDragThreshold = false;
        public void OnPointerDown(PointerEventData data)
        {
            if (navigationBlocked || previewBlocked || modalBlocked || IsHeld || data.button == PointerEventData.InputButton.Middle || !ReadPosition(data)) return;
            pointerId = data.pointerId;
            activeButton = data.button;
            StrokeDirection = activeButton == PointerEventData.InputButton.Right ? -1 : 1;
            StrokeStarted?.Invoke(Position);
        }
        public void OnDrag(PointerEventData data)
        {
            if (data.pointerId == pointerId && data.button == activeButton) ReadPosition(data);
        }
        public void OnPointerUp(PointerEventData data)
        {
            if (data.pointerId == pointerId && data.button == activeButton) { ReadPosition(data); CancelStroke(); }
        }
        public void OnPointerExit(PointerEventData data)
        {
            if (data.pointerId != pointerId) return;
            IsInside = false; PathVersion++;
        }
        public void OnPointerEnter(PointerEventData data)
        {
            if (data.pointerId == pointerId) { ReadPosition(data); PathVersion++; }
        }
        private bool ReadPosition(PointerEventData data)
            => UpdateScreenPosition(data.position, data.pressEventCamera);

        public bool UpdateScreenPosition(Vector2 screen, Camera eventCamera = null)
        {
            if (!surface) surface = (RectTransform)transform;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(surface, screen,
                eventCamera, out var point)) return false;
            var rect = surface.rect;
            bool inside = rect.Contains(point) && (!viewport || RectTransformUtility.RectangleContainsScreenPoint(viewport, screen, eventCamera));
            if (inside != IsInside) PathVersion++;
            IsInside = inside;
            if (!inside) return false;
            Position = new Vector2((point.x - rect.xMin) / rect.width, (point.y - rect.yMin) / rect.height);
            return true;
        }
        public void SetNavigationBlocked(bool blocked)
        {
            navigationBlocked = blocked;
            if (blocked) CancelStroke();
        }
        public void CancelStroke()
        {
            if (!IsHeld) return;
            pointerId = int.MinValue;
            StrokeEnded?.Invoke();
        }
        private void OnDisable() => CancelStroke();
        private void OnApplicationFocus(bool focused) { if (!focused) CancelStroke(); }
        private void OnApplicationPause(bool paused) { if (paused) CancelStroke(); }
    }
}
