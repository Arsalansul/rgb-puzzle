using UnityEngine;
using UnityEngine.InputSystem;
using System;
using RGBPixelCanvas.Canvas;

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
        private InputAction point, zoom, pan, preview, red, green, blue, cancel, eyedropper, savedColor;
        public event Action EyedropperRequested;
        public event Action SavedColorRequested;
        public event Action<PaintChannel> ChannelRequested;
        public event Action CancelRequested;
        public bool IsSuspended { get; set; }
        public bool PreviewHeld => !IsSuspended && Application.isFocused && preview != null && preview.IsPressed();
        public Vector2 Position => point?.ReadValue<Vector2>() ?? Vector2.zero;
        public float ZoomDelta => zoom?.ReadValue<float>() ?? 0;
        public bool PanPressed => pan != null && pan.WasPressedThisFrame();
        public bool PanHeld => pan != null && pan.IsPressed();
        public bool HasPointer => !IsSuspended && point != null && point.controls.Count > 0 && Application.isFocused;
        private void Awake()
        {
            if (!actions) { enabled = false; return; }
            instance = Instantiate(actions);
            point = instance.FindAction("Canvas/Point", true);
            zoom = instance.FindAction("Canvas/Zoom", true);
            pan = instance.FindAction("Canvas/Pan", true);
            preview = instance.FindAction("Canvas/Preview", true);
            red = instance.FindAction("Canvas/SelectRed", true);
            green = instance.FindAction("Canvas/SelectGreen", true);
            blue = instance.FindAction("Canvas/SelectBlue", true);
            cancel = instance.FindAction("Canvas/Cancel", true);
            eyedropper = instance.FindAction("Canvas/Eyedropper");
            savedColor = instance.FindAction("Canvas/SelectSavedColor");
        }
        private void Update()
        {
            if (!Application.isFocused) return;
            if (cancel != null && cancel.WasPressedThisFrame()) CancelRequested?.Invoke();
            if (IsSuspended) return;
            if (eyedropper != null && eyedropper.WasPressedThisFrame()) EyedropperRequested?.Invoke();
            if (savedColor != null && savedColor.WasPressedThisFrame()) SavedColorRequested?.Invoke();
            if (red != null && red.WasPressedThisFrame()) ChannelRequested?.Invoke(PaintChannel.Red);
            if (green != null && green.WasPressedThisFrame()) ChannelRequested?.Invoke(PaintChannel.Green);
            if (blue != null && blue.WasPressedThisFrame()) ChannelRequested?.Invoke(PaintChannel.Blue);
        }
        private void OnEnable() => instance?.Enable();
        private void OnDisable() => instance?.Disable();
        private void OnDestroy() { if (instance) Destroy(instance); }
    }
}
