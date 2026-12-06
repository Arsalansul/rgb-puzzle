using RGBPixelCanvas.Canvas;
using RGBPixelCanvas.Input;
using RGBPixelCanvas.Painting;
using UnityEngine;

namespace RGBPixelCanvas.UI
{
    public sealed class BrushGymController : MonoBehaviour
    {
        [SerializeField] private BrushSettings settings;
        [SerializeField] private CanvasTextureView canvasView;
        [SerializeField] private CanvasPointerInput pointerInput;
        [SerializeField] private BrushPaletteView paletteView;
        private RgbCanvasModel model;
        private LocalPaintProcessor processor;
        private BrushPresenter presenter;

        private void Awake()
        {
            if (!settings || !canvasView || !pointerInput || !paletteView || !paletteView.IsConfigured)
            {
                Debug.LogError("BrushGym: assign settings, canvas, pointer input and all palette buttons in Inspector.", this);
                enabled = false;
                return;
            }
            model = new RgbCanvasModel(settings.CanvasSize, settings.CanvasSize);
            processor = new LocalPaintProcessor(model, settings.UndoLimit);
            canvasView.Initialize(model, processor, settings.UnderpaintingBrightness);
        }
        private void OnEnable()
        {
            if (model != null)
                presenter = new BrushPresenter(model, processor, pointerInput, paletteView, settings);
        }
        private void Update() => presenter?.Tick(Time.unscaledDeltaTime);
        private void OnDisable()
        {
            pointerInput?.CancelStroke();
            presenter?.Dispose(); presenter = null;
        }
        private void OnDestroy() { if (canvasView != null) canvasView.Release(); }
    }
}
