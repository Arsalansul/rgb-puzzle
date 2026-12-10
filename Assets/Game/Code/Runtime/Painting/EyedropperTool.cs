using System;
using RGBPixelCanvas.Canvas;

namespace RGBPixelCanvas.Painting
{
    // Transient tool selection; the sampled RGB belongs to the saved session.
    public sealed class EyedropperTool
    {
        private readonly MixedPalette colors;
        public bool IsPicking { get; private set; }
        public event Action Changed;
        public EyedropperTool(MixedPalette colors) => this.colors = colors ?? throw new ArgumentNullException(nameof(colors));
        public void Toggle() { IsPicking = !IsPicking; Changed?.Invoke(); }
        public void Cancel() { if (!IsPicking) return; IsPicking = false; Changed?.Invoke(); }
        public void SelectColor() { Cancel(); colors.SetEnabled(true); }
        public void Capture(RgbCanvasModel model, int x, int y)
        {
            if (!IsPicking) return;
            if (model.Maximum != 100) throw new ArgumentException("Expected 0–100 canvas", nameof(model));
            var value = new MixedColor(model.GetChannel(x, y, PaintChannel.Red),
                model.GetChannel(x, y, PaintChannel.Green), model.GetChannel(x, y, PaintChannel.Blue));
            Cancel(); colors.SetActive(value); colors.SetEnabled(true);
        }
    }
}
