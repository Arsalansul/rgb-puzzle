using UnityEngine;
using UnityEngine.InputSystem;

namespace RGBPixelCanvas.Input
{
    public interface ICanvasNavigationInput
    {
        Vector2 Position { get; }
        float ZoomDelta { get; }
        bool PanPressed { get; }
        bool PanHeld { get; }
        bool HasPointer { get; }
    }

    // Owns a private action instance; bindings live in the editable Input Actions asset.
    public sealed class CanvasNavigationInput : MonoBehaviour, ICanvasNavigationInput
    {
        [SerializeField] private InputActionAsset actions;
        private InputActionAsset instance;
        private InputAction point, zoom, pan, preview;
        public bool PreviewHeld => Application.isFocused && preview != null && preview.IsPressed();
        public Vector2 Position => point?.ReadValue<Vector2>() ?? Vector2.zero;
        public float ZoomDelta => zoom?.ReadValue<float>() ?? 0;
        public bool PanPressed => pan != null && pan.WasPressedThisFrame();
        public bool PanHeld => pan != null && pan.IsPressed();
        public bool HasPointer => point != null && point.controls.Count > 0 && Application.isFocused;
        private void Awake()
        {
            if (!actions) { enabled = false; return; }
            instance = Instantiate(actions);
            point = instance.FindAction("Canvas/Point", true);
            zoom = instance.FindAction("Canvas/Zoom", true);
            pan = instance.FindAction("Canvas/Pan", true);
            preview = instance.FindAction("Canvas/Preview", true);
        }
        private void OnEnable() => instance?.Enable();
        private void OnDisable() => instance?.Disable();
        private void OnDestroy() { if (instance) Destroy(instance); }
    }
}
