using System;
using RGBPixelCanvas.Canvas;
using RGBPixelCanvas.Input;
using RGBPixelCanvas.Painting;
using UnityEngine;

namespace RGBPixelCanvas.UI
{
    public sealed class BrushPresenter : IDisposable
    {
        private readonly RgbCanvasModel model;
        private readonly IPaintCommandProcessor processor;
        private readonly CanvasPointerInput input;
        private readonly BrushPaletteView palette;
        private readonly BrushSettings settings;
        private readonly PaintCadence cadence;
        private Vector2Int previous;
        private int pathVersion;
        private bool drawing;
        private readonly MixedPalette colors;
        private readonly EyedropperTool eyedropper;
        private bool colorStroke;
        private MixedColor strokeColor;
        private PaintChannel channel = PaintChannel.Blue;
        private int strength;
        public int Strength => strength;
        public BrushPresenter(RgbCanvasModel model, IPaintCommandProcessor processor,
            CanvasPointerInput input, BrushPaletteView palette, BrushSettings settings,
            MixedPalette colors = null, EyedropperTool eyedropper = null)
        {
            this.model = model; this.processor = processor; this.input = input;
            this.palette = palette; this.settings = settings;
            strength = Mathf.Clamp(settings.Amount, 1, 100);
            this.colors = colors; this.eyedropper = eyedropper;
            if (colors != null) colors.Changed += ToolChanged;
            if (eyedropper != null) eyedropper.Changed += ToolChanged;
            cadence = new PaintCadence(settings.ImpactsPerSecond);
            input.StrokeStarted += Begin;
            input.StrokeEnded += End;
            palette.ChannelRequested += SelectChannel;
            RefreshPalette();
        }
        private void Begin(Vector2 normalized)
        {
            if (eyedropper != null && eyedropper.IsPicking)
            {
                var pixel = Pixel(normalized);
                bool capture = input.StrokeDirection > 0;
                input.CancelStroke();
                if (capture) eyedropper.Capture(model, pixel.x, pixel.y); else eyedropper.Cancel();
                return;
            }
            colorStroke = colors != null && colors.Enabled;
            strokeColor = colorStroke && input.StrokeDirection > 0 ? colors.Active : default;
            processor.BeginStroke(); cadence.Reset(); drawing = true;
            previous = Pixel(normalized); pathVersion = input.PathVersion;
            Paint(previous, previous);
        }
        public void Tick(float seconds)
        {
            if (!drawing) return;
            if (!input.IsInside) { cadence.Reset(); return; }
            var current = Pixel(input.Position);
            if (pathVersion != input.PathVersion)
            { previous = current; pathVersion = input.PathVersion; cadence.Reset(); }
            int count = cadence.Advance(Math.Min(seconds, .25f));
            var start = previous;
            for (int i = 1; i <= count; i++)
            {
                var next = Vector2Int.RoundToInt(Vector2.Lerp(start, current, i / (float)count));
                Paint(previous, next); previous = next;
            }
        }
        private Vector2Int Pixel(Vector2 normalized) => new Vector2Int(
            Mathf.Clamp((int)(normalized.x * model.Width), 0, model.Width - 1),
            Mathf.Clamp((int)(normalized.y * model.Height), 0, model.Height - 1));
        private void Paint(Vector2Int from, Vector2Int to)
        {
            if (colorStroke)
            {
                processor.Execute(new PaintStrokeCommand(from.x, from.y, to.x, to.y, strokeColor));
                return;
            }
            processor.Execute(new PaintStrokeCommand(from.x, from.y, to.x, to.y, settings.PixelSize, channel, strength * input.StrokeDirection));
        }
        public void SetStrength(int value)
        {
            value = Mathf.Clamp(value, 1, 100);
            if (strength == value) return;
            input.CancelStroke();
            strength = value;
        }
        private void End()
        {
            if (!drawing) return;
            var current = Pixel(input.Position);
            if (input.IsInside && pathVersion == input.PathVersion && previous != current)
                Paint(previous, current);
            drawing = false; processor.EndStroke(); RefreshPalette();
        }
        private void SelectChannel(PaintChannel value)
        { input.CancelStroke(); eyedropper?.Cancel(); colors?.SetEnabled(false); channel = value; RefreshPalette(); }
        private void ToolChanged() { input.CancelStroke(); RefreshPalette(); }
        private void RefreshPalette() => palette.Show(channel, !(colors?.Enabled ?? false) && !(eyedropper?.IsPicking ?? false));
        public void Dispose()
        {
            End();
            input.StrokeStarted -= Begin; input.StrokeEnded -= End;
            palette.ChannelRequested -= SelectChannel;
            if (colors != null) colors.Changed -= ToolChanged;
            if (eyedropper != null) eyedropper.Changed -= ToolChanged;
        }
    }
}
